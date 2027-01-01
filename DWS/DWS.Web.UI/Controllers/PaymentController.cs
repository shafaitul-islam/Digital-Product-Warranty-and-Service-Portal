using System.Globalization;
using System.Net;
using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Entities.Models;
using DWS.Framework.Constants;
using DWS.Framework.Validation;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.Data.SqlClient;
using DWS.Web.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DWS.Web.UI.Controllers;

/// <summary>
/// Handles payment attempts for the signed-in customer's own service requests.
/// Gateway callbacks are anonymous, but a payment is not marked successful until
/// the server validates it with the SSLCOMMERZ validation API.
/// </summary>
[Authorize(Roles = UserRoles.Customer)]
public class PaymentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SslCommerzGatewayClient _gateway;
    private readonly SslCommerzOptions _options;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        SslCommerzGatewayClient gateway,
        IOptions<SslCommerzOptions> options,
        ILogger<PaymentController> logger)
    {
        _context = context;
        _userManager = userManager;
        _gateway = gateway;
        _options = options.Value;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(int serviceRequestId)
    {
        var customer = await _userManager.GetUserAsync(User);
        if (customer == null)
        {
            return Challenge();
        }

        var request = await GetCustomerRequestAsync(serviceRequestId, customer.Id);
        if (request == null)
        {
            return NotFound();
        }

        if (request.Status is not (
                ServiceRequestStatus.Assigned or
                ServiceRequestStatus.InProgress or
                ServiceRequestStatus.Completed))
        {
            TempData["ErrorMessage"] = "Payment is available after the request is assigned and the service staff submits an estimate.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        var chargeLimit = request.FinalServiceCharge ?? request.ServiceCharge;
        var totalPaid = await GetTotalPaidAsync(serviceRequestId);
        var remainingAmount = chargeLimit - totalPaid;

        if (chargeLimit <= 0m || remainingAmount <= 0m)
        {
            TempData["SuccessMessage"] = "No remaining payment is due for this service request.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        var pendingPaymentExists = await _context.Payments.AnyAsync(payment =>
            payment.ServiceRequestId == serviceRequestId &&
            payment.CustomerId == customer.Id &&
            payment.Status == PaymentStatus.Pending);

        if (pendingPaymentExists)
        {
            TempData["ErrorMessage"] =
                "A payment session is already pending. Continue it from your Service Requests page.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        return View(new PaymentCheckoutViewModel
        {
            ServiceRequestId = request.ServiceRequestId,
            ProductName = request.ProductRegistration.Product.Name,
            IssueTitle = request.IssueTitle,
            Amount = remainingAmount,
            PaymentAmount = remainingAmount,
            PhoneNumber = customer.PhoneNumber ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Initiate(PaymentCheckoutViewModel model)
    {
        var customer = await _userManager.GetUserAsync(User);
        if (customer == null)
        {
            return Challenge();
        }

        var request = await GetCustomerRequestAsync(model.ServiceRequestId, customer.Id);
        if (request == null)
        {
            return NotFound();
        }

        // Reload the approved charge and paid total from the database.
        model.ProductName = request.ProductRegistration.Product.Name;
        model.IssueTitle = request.IssueTitle;
        var chargeLimit = request.FinalServiceCharge ?? request.ServiceCharge;
        var totalPaid = await GetTotalPaidAsync(request.ServiceRequestId);
        var remainingAmount = chargeLimit - totalPaid;
        model.Amount = Math.Max(0m, remainingAmount);

        if (request.Status is not (
                ServiceRequestStatus.Assigned or
                ServiceRequestStatus.InProgress or
                ServiceRequestStatus.Completed))
        {
            ModelState.AddModelError(string.Empty,
                "Payment is available after the request is assigned and the service staff submits an estimate.");
        }

        if (remainingAmount <= 0m)
        {
            TempData["SuccessMessage"] = "No remaining payment is due for this service request.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        if (!MoneyRules.HasAtMostTwoDecimalPlaces(model.PaymentAmount))
        {
            ModelState.AddModelError(nameof(model.PaymentAmount),
                "Enter an amount with no more than two decimal places.");
        }

        if (model.PaymentAmount <= 0m || model.PaymentAmount > remainingAmount)
        {
            ModelState.AddModelError(nameof(model.PaymentAmount),
                $"Enter an amount from BDT 0.01 up to the remaining balance of BDT {remainingAmount:N2}.");
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            ModelState.AddModelError(string.Empty,
                "Add an email address to your account before making a payment.");
        }

        if (!ModelState.IsValid)
        {
            return View("Checkout", model);
        }

        var activeAttemptExists = await _context.Payments.AnyAsync(payment =>
            payment.ServiceRequestId == request.ServiceRequestId &&
            payment.CustomerId == customer.Id &&
            payment.Status == PaymentStatus.Pending);

        if (activeAttemptExists)
        {
            TempData["ErrorMessage"] =
                "A payment session is already pending. Continue it from your Service Requests page instead of starting another payment.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        var payment = new Payment
        {
            ServiceRequestId = request.ServiceRequestId,
            CustomerId = customer.Id,
            Amount = model.PaymentAmount,
            Currency = "BDT",
            TransactionId = "DWS" + Guid.NewGuid().ToString("N")[..24],
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Payments.Add(payment);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsPendingPaymentConflict(exception))
        {
            TempData["ErrorMessage"] =
                "Another payment attempt was started for this request. Continue that payment from your Service Requests page.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        try
        {
            var publicBaseUrl = GetPublicBaseUrl();
            var fields = new Dictionary<string, string>
            {
                ["store_id"] = _options.StoreId,
                ["store_passwd"] = _options.StorePassword,
                ["total_amount"] = payment.Amount.ToString("0.00", CultureInfo.InvariantCulture),
                ["currency"] = payment.Currency,
                ["tran_id"] = payment.TransactionId,
                ["success_url"] = publicBaseUrl + "/Payment/Success",
                ["fail_url"] = publicBaseUrl + "/Payment/Fail",
                ["cancel_url"] = publicBaseUrl + "/Payment/Cancel",
                ["ipn_url"] = publicBaseUrl + "/Payment/Ipn",
                ["cus_name"] = customer.FullName,
                ["cus_email"] = customer.Email,
                ["cus_add1"] = model.BillingAddress.Trim(),
                ["cus_city"] = model.City.Trim(),
                ["cus_postcode"] = model.PostCode.Trim(),
                ["cus_country"] = "Bangladesh",
                ["cus_phone"] = model.PhoneNumber.Trim(),
                ["shipping_method"] = "NO",
                ["num_of_item"] = "1",
                ["product_name"] = $"Service request #{request.ServiceRequestId}",
                ["product_category"] = "After-sales service",
                ["product_profile"] = "general"
            };

            var gatewayResponse = await _gateway.InitiateAsync(fields);

            if (gatewayResponse?.Status != "SUCCESS" ||
                string.IsNullOrWhiteSpace(gatewayResponse.GatewayPageUrl) ||
                !Uri.TryCreate(gatewayResponse.GatewayPageUrl, UriKind.Absolute, out var gatewayUri) ||
                gatewayUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(
                    gatewayUri.Host,
                    "sandbox.sslcommerz.com",
                    StringComparison.OrdinalIgnoreCase))
            {
                payment.Status = PaymentStatus.Failed;
                payment.GatewayStatus = "SESSION_INIT_FAILED";
                await _context.SaveChangesAsync();

                _logger.LogWarning(
                    "SSLCOMMERZ session initiation failed for transaction {TransactionId}: {Reason}",
                    payment.TransactionId,
                    gatewayResponse?.FailedReason);

                TempData["ErrorMessage"] =
                    "Unable to start the sandbox payment session. Check the gateway credentials and try again.";
                return RedirectToAction("ServiceRequests", "Customer");
            }

            payment.SessionKey = gatewayResponse.SessionKey;
            payment.GatewayPageUrl = gatewayUri.AbsoluteUri;
            payment.GatewayStatus = "SESSION_CREATED";
            await _context.SaveChangesAsync();

            return Redirect(gatewayUri.AbsoluteUri);
        }
        catch (Exception exception)
        {
            payment.Status = PaymentStatus.Failed;
            payment.GatewayStatus = "SESSION_ERROR";
            await _context.SaveChangesAsync();

            _logger.LogError(
                exception,
                "Could not initiate SSLCOMMERZ transaction {TransactionId}.",
                payment.TransactionId);

            TempData["ErrorMessage"] =
                "Payment gateway is not available. Verify your sandbox settings and try again.";
            return RedirectToAction("ServiceRequests", "Customer");
        }
    }

    // Records the customer's choice to pay cash after service completion.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestCashPayment(int serviceRequestId, decimal amount)
    {
        var customer = await _userManager.GetUserAsync(User);
        if (customer == null)
        {
            return Challenge();
        }

        var request = await GetCustomerRequestAsync(serviceRequestId, customer.Id);
        if (request == null)
        {
            return NotFound();
        }

        var chargeLimit = request.FinalServiceCharge ?? request.ServiceCharge;
        var totalPaid = await GetTotalPaidAsync(serviceRequestId);
        var remainingAmount = chargeLimit - totalPaid;

        if (request.Status is not (
                ServiceRequestStatus.Assigned or
                ServiceRequestStatus.InProgress or
                ServiceRequestStatus.Completed) ||
            remainingAmount <= 0m)
        {
            TempData["ErrorMessage"] = "Cash payment is available after the request is assigned and an estimate has been submitted.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        if (!MoneyRules.HasAtMostTwoDecimalPlaces(amount))
        {
            TempData["ErrorMessage"] = "Enter a cash amount with no more than two decimal places.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        if (amount <= 0m || amount > remainingAmount)
        {
            TempData["ErrorMessage"] = $"Enter a cash amount up to the remaining balance of BDT {remainingAmount:N2}.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        var pendingExists = await _context.Payments.AnyAsync(payment =>
            payment.ServiceRequestId == serviceRequestId &&
            payment.CustomerId == customer.Id &&
            payment.Status == PaymentStatus.Pending);

        if (pendingExists)
        {
            TempData["ErrorMessage"] = "A payment is already awaiting processing for this service request.";
            return RedirectToAction("ServiceRequests", "Customer");
        }

        _context.Payments.Add(new Payment
        {
            ServiceRequestId = serviceRequestId,
            CustomerId = customer.Id,
            Amount = amount,
            Currency = "BDT",
            TransactionId = "CASH" + Guid.NewGuid().ToString("N")[..24],
            Status = PaymentStatus.Pending,
            GatewayStatus = "CASH_PENDING",
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsPendingPaymentConflict(exception))
        {
            TempData["ErrorMessage"] =
                "Another payment attempt is already awaiting processing for this request.";
            return RedirectToAction("ServiceRequests", "Customer");
        }
        TempData["SuccessMessage"] = "Cash payment selected. The administrator will confirm it after receiving the cash.";
        return RedirectToAction("ServiceRequests", "Customer");
    }

    [AllowAnonymous]
    [AcceptVerbs("GET", "POST")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Success()
    {
        var transactionId = await ReadGatewayValueAsync("tran_id");
        var validationId = await ReadGatewayValueAsync("val_id");

        var paid = await ValidateAndCompletePaymentAsync(transactionId, validationId);
        var requiresAdminReview = !paid &&
            await _context.Payments.AnyAsync(payment =>
                payment.TransactionId == transactionId &&
                payment.Status == PaymentStatus.Pending &&
                payment.GatewayStatus == "RISK_REVIEW");

        if (paid)
        {
            TempData["SuccessMessage"] =
                "Payment verified successfully. Your service request payment balance has been updated.";
        }
        else if (requiresAdminReview)
        {
            TempData["SuccessMessage"] =
                "Your payment was received by the gateway and is awaiting administrator risk review. It has not been marked as paid yet.";
        }
        else
        {
            TempData["ErrorMessage"] =
                "We could not verify this payment. Your request has not been marked as paid.";
        }

        return RedirectToAction("ServiceRequests", "Customer");
    }

    [AllowAnonymous]
    [AcceptVerbs("GET", "POST")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Fail()
    {
        var transactionId = await ReadGatewayValueAsync("tran_id");
        await MarkAttemptAsync(transactionId, PaymentStatus.Failed, "GATEWAY_FAILED");
        TempData["ErrorMessage"] =
            "The payment was not completed. You can try again from your service requests.";
        return RedirectToAction("ServiceRequests", "Customer");
    }

    [AllowAnonymous]
    [AcceptVerbs("GET", "POST")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Cancel()
    {
        var transactionId = await ReadGatewayValueAsync("tran_id");
        await MarkAttemptAsync(transactionId, PaymentStatus.Cancelled, "GATEWAY_CANCELLED");
        TempData["ErrorMessage"] =
            "Payment was cancelled. You can try again from your service requests.";
        return RedirectToAction("ServiceRequests", "Customer");
    }

    [AllowAnonymous]
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Ipn()
    {
        var transactionId = await ReadGatewayValueAsync("tran_id");
        var gatewayStatus = await ReadGatewayValueAsync("status");

        if (string.Equals(gatewayStatus, "VALID", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(gatewayStatus, "VALIDATED", StringComparison.OrdinalIgnoreCase))
        {
            var validationId = await ReadGatewayValueAsync("val_id");
            var paid = await ValidateAndCompletePaymentAsync(transactionId, validationId);

            if (paid)
            {
                return Ok("Payment notification validated.");
            }

            // A valid transaction with risk_level = 1 is intentionally held for Admin review.
            // Acknowledge the IPN so the gateway does not keep retrying the same reviewed payment.
            var requiresAdminReview = await _context.Payments
                .AsNoTracking()
                .AnyAsync(payment =>
                    payment.TransactionId == transactionId &&
                    payment.Status == PaymentStatus.Pending &&
                    payment.GatewayStatus == "RISK_REVIEW");

            return requiresAdminReview
                ? Ok("Payment notification received. The transaction is awaiting administrator review.")
                : BadRequest("Payment validation failed.");
        }

        PaymentStatus paymentStatus;
        if (string.Equals(gatewayStatus, "FAILED", StringComparison.OrdinalIgnoreCase))
        {
            paymentStatus = PaymentStatus.Failed;
        }
        else if (string.Equals(gatewayStatus, "CANCELLED", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(gatewayStatus, "EXPIRED", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(gatewayStatus, "UNATTEMPTED", StringComparison.OrdinalIgnoreCase))
        {
            paymentStatus = PaymentStatus.Cancelled;
        }
        else
        {
            _logger.LogWarning(
                "Received an unsupported SSLCOMMERZ IPN status {GatewayStatus} for transaction {TransactionId}.",
                gatewayStatus,
                transactionId);
            return BadRequest("Unsupported payment notification status.");
        }

        await MarkAttemptAsync(transactionId, paymentStatus, gatewayStatus);
        return Ok("Payment notification received.");
    }

    private static bool IsPendingPaymentConflict(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException &&
            (sqlException.Number is 2601 or 2627) &&
            sqlException.Message.Contains(
                "IX_Payments_ServiceRequestId_Pending",
                StringComparison.OrdinalIgnoreCase);
    }

    private async Task<ServiceRequest?> GetCustomerRequestAsync(
        int serviceRequestId,
        int customerId)
    {
        return await _context.ServiceRequests
            .Include(request => request.ProductRegistration)
                .ThenInclude(registration => registration.Product)
            .FirstOrDefaultAsync(request =>
                request.ServiceRequestId == serviceRequestId &&
                request.ProductRegistration.CustomerId == customerId);
    }

    private async Task<decimal> GetTotalPaidAsync(int serviceRequestId)
    {
        return await _context.Payments
            .Where(payment => payment.ServiceRequestId == serviceRequestId &&
                              payment.Status == PaymentStatus.Success)
            .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;
    }

    private async Task<bool> ValidateAndCompletePaymentAsync(
        string transactionId,
        string validationId)
    {
        if (string.IsNullOrWhiteSpace(transactionId) ||
            string.IsNullOrWhiteSpace(validationId))
        {
            return false;
        }

        var payment = await _context.Payments
            .Include(item => item.ServiceRequest)
                .ThenInclude(request => request.ProductRegistration)
            .FirstOrDefaultAsync(item => item.TransactionId == transactionId);

        if (payment == null)
        {
            _logger.LogWarning(
                "Received an SSLCOMMERZ callback for unknown transaction {TransactionId}.",
                transactionId);
            return false;
        }

        if (payment.Status == PaymentStatus.Success)
        {
            return true;
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return false;
        }

        var validation = await _gateway.ValidateAsync(validationId);
        if (validation == null ||
            validation.ApiConnect != "DONE" ||
            validation.Status is not ("VALID" or "VALIDATED") ||
            !string.Equals(validation.TransactionId, payment.TransactionId, StringComparison.Ordinal) ||
            !string.Equals(validation.ValidationId, validationId, StringComparison.Ordinal) ||
            !string.Equals(validation.Currency, payment.Currency, StringComparison.OrdinalIgnoreCase) ||
            payment.CustomerId != payment.ServiceRequest.ProductRegistration.CustomerId ||
            payment.ServiceRequest.Status is not (
                ServiceRequestStatus.Assigned or
                ServiceRequestStatus.InProgress or
                ServiceRequestStatus.Completed) ||
            !decimal.TryParse(
                validation.Amount,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var validatedAmount) ||
            validatedAmount != payment.Amount ||
            payment.Amount <= 0m ||
            payment.Amount + (await GetTotalPaidAsync(payment.ServiceRequestId)) >
                (payment.ServiceRequest.FinalServiceCharge ?? payment.ServiceRequest.ServiceCharge))
        {
            _logger.LogWarning(
                "SSLCOMMERZ validation failed for transaction {TransactionId}.",
                transactionId);
            return false;
        }

        // SSLCOMMERZ instructs merchants to hold transactions with risk_level = 1 for review.
        if (validation.RiskLevel == "1")
        {
            // Keep the attempt pending until an administrator reviews the provider transaction.
            payment.GatewayStatus = "RISK_REVIEW";
            payment.ValidationId = validation.ValidationId;
            payment.BankTransactionId = validation.BankTransactionId;
            payment.CardType = validation.CardType;
            await _context.SaveChangesAsync();
            _logger.LogWarning(
                "Transaction {TransactionId} requires manual risk review.",
                transactionId);
            return false;
        }

        payment.Status = PaymentStatus.Success;
        payment.GatewayStatus = validation.Status;
        payment.ValidationId = validation.ValidationId;
        payment.BankTransactionId = validation.BankTransactionId;
        payment.CardType = validation.CardType;
        payment.PaidAt = DateTime.UtcNow;

        _context.Notifications.Add(new Notification
        {
            UserId = payment.CustomerId,
            Title = "Service payment received",
            Message = $"Your payment of BDT {payment.Amount:N2} for service request #{payment.ServiceRequestId} was verified.",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return true;
    }

    private async Task MarkAttemptAsync(
        string transactionId,
        PaymentStatus status,
        string gatewayStatus)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
        {
            return;
        }

        var payment = await _context.Payments.FirstOrDefaultAsync(item =>
            item.TransactionId == transactionId &&
            item.Status == PaymentStatus.Pending &&
            item.GatewayStatus != "RISK_REVIEW");

        if (payment == null)
        {
            return;
        }

        payment.Status = status;
        payment.GatewayStatus = gatewayStatus;
        await _context.SaveChangesAsync();
    }

    private async Task<string> ReadGatewayValueAsync(string key)
    {
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            return form[key].ToString();
        }

        return Request.Query[key].ToString();
    }

    private string GetPublicBaseUrl()
    {
        if (string.IsNullOrWhiteSpace(_options.PublicBaseUrl))
        {
            throw new InvalidOperationException(
                "Set SslCommerz:PublicBaseUrl to your public HTTPS website URL before starting a sandbox payment.");
        }

        var baseUrl = _options.PublicBaseUrl;

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) ||
            IPAddress.TryParse(uri.Host, out var address) && IPAddress.IsLoopback(address))
        {
            throw new InvalidOperationException(
                "SslCommerz:PublicBaseUrl must be a public HTTPS URL. For localhost testing, use a public HTTPS tunnel URL such as ngrok.");
        }

        return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
    }
}
