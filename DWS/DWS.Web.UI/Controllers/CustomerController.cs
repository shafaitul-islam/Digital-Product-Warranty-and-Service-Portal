// Purpose: Handles the customer dashboard and customer product services.

using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Entities.Models;
using DWS.Framework.Constants;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DWS.Web.UI.Controllers;

// Only signed-in customers can access these pages.
[Authorize(Roles = UserRoles.Customer)]
public class CustomerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    public CustomerController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Shows live product, warranty, service and notification information.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var today = DateTime.UtcNow.Date;
        var nextMonth = today.AddDays(30);

        var registrations = _context.ProductRegistrations
            .Where(r => r.CustomerId == customer.Id);

        var viewModel = new CustomerDashboardViewModel
        {
            CustomerName = customer.FullName,
            CustomerEmail = customer.Email ?? string.Empty,
            TotalProducts = await registrations.CountAsync(),
            PendingRegistrations = await registrations.CountAsync(
                r => r.Status == RegistrationStatus.Pending),
            ApprovedProducts = await registrations.CountAsync(
                r => r.Status == RegistrationStatus.Approved),
            ActiveWarranties = await _context.Warranties.CountAsync(w =>
                w.IsActive &&
                w.StartDate <= today &&
                w.EndDate >= today &&
                w.ProductRegistration.CustomerId == customer.Id),
            ExpiringWarranties = await _context.Warranties.CountAsync(w =>
                w.IsActive &&
                w.EndDate >= today &&
                w.EndDate <= nextMonth &&
                w.ProductRegistration.CustomerId == customer.Id),
            OpenServiceRequests = await _context.ServiceRequests.CountAsync(s =>
                s.ProductRegistration.CustomerId == customer.Id &&
                (s.Status == ServiceRequestStatus.Pending ||
                 s.Status == ServiceRequestStatus.Assigned ||
                 s.Status == ServiceRequestStatus.InProgress)),
            UnreadNotifications = await _context.Notifications.CountAsync(n =>
                n.UserId == customer.Id && !n.IsRead)
        };

        // Gets the customer's latest registered products.
        viewModel.RecentProducts = await registrations
            .OrderByDescending(r => r.RegistrationDate)
            .Take(5)
            .Select(r => new CustomerProductItemViewModel
            {
                ProductRegistrationId = r.ProductRegistrationId,
                ProductId = r.ProductId,
                ProductName = r.Product.Name,
                BrandName = r.Product.Brand.Name,
                CategoryName = r.Product.Category.Name,
                ModelNumber = r.Product.ModelNumber,
                SerialNumber = r.SerialNumber,
                PurchaseDate = r.PurchaseDate,
                RegistrationDate = r.RegistrationDate,
                RegistrationStatus = r.Status.ToString(),
                WarrantyEndDate = _context.Warranties
                    .Where(w => w.ProductRegistrationId == r.ProductRegistrationId)
                    .Select(w => (DateTime?)w.EndDate)
                    .FirstOrDefault(),
                HasActiveWarranty = _context.Warranties.Any(w =>
                    w.ProductRegistrationId == r.ProductRegistrationId &&
                    w.IsActive &&
                    w.StartDate <= today &&
                    w.EndDate >= today)
            })
            .ToListAsync();

        // Gets the customer's latest service requests.
        viewModel.RecentServiceRequests = await _context.ServiceRequests
            .Where(s => s.ProductRegistration.CustomerId == customer.Id)
            .OrderByDescending(s => s.RequestDate)
            .Take(5)
            .Select(s => new CustomerServiceRequestItemViewModel
            {
                ServiceRequestId = s.ServiceRequestId,
                ProductName = s.ProductRegistration.Product.Name,
                SerialNumber = s.ProductRegistration.SerialNumber,
                IssueTitle = s.IssueTitle,
                RequestDate = s.RequestDate,
                Status = s.Status.ToString(),
                StaffNotes = s.StaffNotes
            })
            .ToListAsync();

        // Gets the latest notifications for this customer.
        viewModel.RecentNotifications = await _context.Notifications
            .Where(n => n.UserId == customer.Id)
            .OrderByDescending(n => n.CreatedAt)
            .Take(4)
            .Select(n => new CustomerNotificationItemViewModel
            {
                NotificationId = n.NotificationId,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();

        return View(viewModel);
    }

    // Shows all products registered by the current customer.
    [HttpGet]
    public async Task<IActionResult> MyProducts()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var today = DateTime.UtcNow.Date;
        var viewModel = new CustomerProductsViewModel
        {
            CustomerName = customer.FullName,
            Products = await _context.ProductRegistrations
                .Where(r => r.CustomerId == customer.Id)
                .OrderByDescending(r => r.RegistrationDate)
                .Select(r => new CustomerProductItemViewModel
                {
                    ProductRegistrationId = r.ProductRegistrationId,
                    ProductId = r.ProductId,
                    ProductName = r.Product.Name,
                    BrandName = r.Product.Brand.Name,
                    CategoryName = r.Product.Category.Name,
                    ModelNumber = r.Product.ModelNumber,
                    SerialNumber = r.SerialNumber,
                    PurchaseDate = r.PurchaseDate,
                    RegistrationDate = r.RegistrationDate,
                    RegistrationStatus = r.Status.ToString(),
                    WarrantyEndDate = _context.Warranties
                        .Where(w => w.ProductRegistrationId == r.ProductRegistrationId)
                        .Select(w => (DateTime?)w.EndDate)
                        .FirstOrDefault(),
                    HasActiveWarranty = _context.Warranties.Any(w =>
                        w.ProductRegistrationId == r.ProductRegistrationId &&
                        w.IsActive &&
                        w.StartDate <= today &&
                        w.EndDate >= today)
                })
                .ToListAsync()
        };

        viewModel.TotalProducts = viewModel.Products.Count;
        viewModel.PendingApprovals = viewModel.Products.Count(
            p => p.RegistrationStatus == RegistrationStatus.Pending.ToString());
        viewModel.ActiveWarranties = viewModel.Products.Count(
            p => p.HasActiveWarranty);

        return View(viewModel);
    }

    // Shows the form used to register a product.
    [HttpGet]
    public async Task<IActionResult> RegisterProduct()
    {
        var viewModel = new RegisterProductViewModel();
        await LoadAvailableProductsAsync(viewModel);
        return View(viewModel);
    }

    // Saves a new product registration for the current customer.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterProduct(RegisterProductViewModel model)
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        if (model.PurchaseDate.Date > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(
                nameof(model.PurchaseDate),
                "Purchase date cannot be in the future.");
        }

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.ProductId == model.ProductId && p.IsActive);

        if (product == null)
        {
            ModelState.AddModelError(
                nameof(model.ProductId),
                "Select an active product from the list.");
        }

        var serialNumber = model.SerialNumber.Trim();
        if (product != null && await _context.ProductRegistrations.AnyAsync(r =>
                r.ProductId == model.ProductId &&
                r.SerialNumber == serialNumber))
        {
            ModelState.AddModelError(
                nameof(model.SerialNumber),
                "This serial number is already registered for this product.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAvailableProductsAsync(model);
            return View(model);
        }

        var registration = new ProductRegistration
        {
            ProductId = model.ProductId,
            CustomerId = customer.Id,
            SerialNumber = serialNumber,
            PurchaseDate = model.PurchaseDate.Date,
            RegistrationDate = DateTime.UtcNow,
            Status = RegistrationStatus.Pending
        };

        _context.ProductRegistrations.Add(registration);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Your product registration was submitted for review.";

        return RedirectToAction(nameof(MyProducts));
    }

    // Shows all warranty records for the current customer's products.
    [HttpGet]
    public async Task<IActionResult> MyWarranties()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var today = DateTime.UtcNow.Date;
        var viewModel = new CustomerWarrantiesViewModel
        {
            Warranties = await _context.Warranties
                .Where(w => w.ProductRegistration.CustomerId == customer.Id)
                .OrderByDescending(w => w.EndDate)
                .Select(w => new CustomerWarrantyItemViewModel
                {
                    WarrantyId = w.WarrantyId,
                    ProductRegistrationId = w.ProductRegistrationId,
                    ProductName = w.ProductRegistration.Product.Name,
                    BrandName = w.ProductRegistration.Product.Brand.Name,
                    SerialNumber = w.ProductRegistration.SerialNumber,
                    StartDate = w.StartDate,
                    EndDate = w.EndDate,
                    DurationInMonths = w.DurationInMonths,
                    IsCurrentlyValid = w.IsActive &&
                        w.StartDate <= today &&
                        w.EndDate >= today
                })
                .ToListAsync()
        };

        return View(viewModel);
    }

    // Shows all service requests submitted by the current customer.
    [HttpGet]
    public async Task<IActionResult> ServiceRequests()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var today = DateTime.UtcNow.Date;
        var viewModel = new CustomerServiceRequestsViewModel
        {
            Requests = await _context.ServiceRequests
                .Where(s => s.ProductRegistration.CustomerId == customer.Id)
                .OrderByDescending(s => s.RequestDate)
                .Select(s => new CustomerServiceRequestItemViewModel
                {
                    ServiceRequestId = s.ServiceRequestId,
                    ProductName = s.ProductRegistration.Product.Name,
                    SerialNumber = s.ProductRegistration.SerialNumber,
                    IssueTitle = s.IssueTitle,
                    RequestDate = s.RequestDate,
                    Status = s.Status.ToString(),
                    StaffNotes = s.StaffNotes,
                    AdminRemarks = s.AdminRemarks,
                    ServiceCharge = s.ServiceCharge,
                    FinalServiceCharge = s.FinalServiceCharge,
                    ChargeToPay = s.FinalServiceCharge ?? s.ServiceCharge,
                    TotalPaid = _context.Payments
                        .Where(payment => payment.ServiceRequestId == s.ServiceRequestId &&
                                          payment.CustomerId == customer.Id &&
                                          payment.Status == PaymentStatus.Success)
                        .Sum(payment => (decimal?)payment.Amount) ?? 0m,
                    RemainingAmount = (s.FinalServiceCharge ?? s.ServiceCharge) -
                        (_context.Payments
                            .Where(payment => payment.ServiceRequestId == s.ServiceRequestId &&
                                              payment.CustomerId == customer.Id &&
                                              payment.Status == PaymentStatus.Success)
                            .Sum(payment => (decimal?)payment.Amount) ?? 0m),
                    IsChargeFinal = s.FinalServiceCharge.HasValue,
                    HasSuccessfulPayment = (_context.Payments
                        .Where(payment => payment.ServiceRequestId == s.ServiceRequestId &&
                                          payment.CustomerId == customer.Id &&
                                          payment.Status == PaymentStatus.Success)
                        .Sum(payment => (decimal?)payment.Amount) ?? 0m) >=
                        (s.FinalServiceCharge ?? s.ServiceCharge),
                    HasPendingPayment = _context.Payments.Any(payment =>
                        payment.ServiceRequestId == s.ServiceRequestId &&
                        payment.CustomerId == customer.Id &&
                        payment.Status == PaymentStatus.Pending),
                    HasPendingCashPayment = _context.Payments.Any(payment =>
                        payment.ServiceRequestId == s.ServiceRequestId &&
                        payment.CustomerId == customer.Id &&
                        payment.Status == PaymentStatus.Pending &&
                        payment.GatewayStatus == "CASH_PENDING"),
                    HasRiskReviewPayment = _context.Payments.Any(payment =>
                        payment.ServiceRequestId == s.ServiceRequestId &&
                        payment.CustomerId == customer.Id &&
                        payment.Status == PaymentStatus.Pending &&
                        payment.GatewayStatus == "RISK_REVIEW"),
                    IsPhysicalDamage = s.IsPhysicalDamage,
                    RequiresPaidService = s.IsPhysicalDamage ||
                        !_context.Warranties.Any(warranty =>
                            warranty.ProductRegistrationId == s.ProductRegistrationId &&
                            warranty.IsActive &&
                            warranty.StartDate <= today &&
                            warranty.EndDate >= today),
                    PendingPaymentUrl = _context.Payments
                        .Where(payment =>
                            payment.ServiceRequestId == s.ServiceRequestId &&
                            payment.CustomerId == customer.Id &&
                            payment.Status == PaymentStatus.Pending &&
                            payment.GatewayStatus != "RISK_REVIEW")
                        .OrderByDescending(payment => payment.CreatedAt)
                        .Select(payment => payment.GatewayPageUrl)
                        .FirstOrDefault()
                })
                .ToListAsync()
        };

        return View(viewModel);
    }

    // Shows the form used to request service for an approved product.
    [HttpGet]
    public async Task<IActionResult> CreateServiceRequest()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var model = new CreateCustomerServiceRequestViewModel();
        await LoadApprovedProductsAsync(model, customer.Id);
        return View(model);
    }

    // Saves a service request for one of the customer's approved products.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateServiceRequest(
        CreateCustomerServiceRequestViewModel model)
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var registration = await _context.ProductRegistrations
            .FirstOrDefaultAsync(r =>
                r.ProductRegistrationId == model.ProductRegistrationId &&
                r.CustomerId == customer.Id &&
                r.Status == RegistrationStatus.Approved);

        if (registration == null)
        {
            ModelState.AddModelError(
                nameof(model.ProductRegistrationId),
                "Select one of your approved products.");
        }

        if (!ModelState.IsValid)
        {
            await LoadApprovedProductsAsync(model, customer.Id);
            return View(model);
        }

        var request = new ServiceRequest
        {
            ProductRegistrationId = model.ProductRegistrationId,
            IssueTitle = model.IssueTitle.Trim(),
            IssueDescription = model.IssueDescription.Trim(),
            CustomerNotes = string.IsNullOrWhiteSpace(model.CustomerNotes)
                ? null
                : model.CustomerNotes.Trim(),
            IsPhysicalDamage = model.IsPhysicalDamage,
            RequestDate = DateTime.UtcNow,
            Status = ServiceRequestStatus.Pending
        };

        _context.ServiceRequests.Add(request);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Your service request was submitted.";

        return RedirectToAction(nameof(ServiceRequests));
    }

    // Displays the warranty coverage rules and exclusions.
    [HttpGet]
    public IActionResult WarrantyPolicy()
    {
        return View();
    }

    // Shows notifications sent to the current customer.
    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var notifications = _context.Notifications
            .Where(n => n.UserId == customer.Id);

        var viewModel = new CustomerNotificationsViewModel
        {
            UnreadCount = await notifications.CountAsync(n => !n.IsRead),
            Notifications = await notifications
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new CustomerNotificationItemViewModel
                {
                    NotificationId = n.NotificationId,
                    Title = n.Title,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync()
        };

        return View(viewModel);
    }

    // Marks a notification as read after checking that it belongs to this customer.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n =>
                n.NotificationId == id && n.UserId == customer.Id);

        if (notification != null && !notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Notifications));
    }

    // Marks all notifications belonging to this customer as read.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        var customer = await GetCustomerAsync();
        if (customer == null)
        {
            return Challenge();
        }

        await _context.Notifications
            .Where(n => n.UserId == customer.Id && !n.IsRead)
            .ExecuteUpdateAsync(update => update.SetProperty(
                n => n.IsRead,
                true));

        return RedirectToAction(nameof(Notifications));
    }

    // Loads active products for the product registration form.
    private async Task LoadAvailableProductsAsync(RegisterProductViewModel model)
    {
        var products = await _context.Products
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.ProductId,
                p.Name,
                BrandName = p.Brand.Name,
                p.ModelNumber
            })
            .ToListAsync();

        model.AvailableProducts = products
            .Select(p => new SelectListItem
            {
                Value = p.ProductId.ToString(),
                Text = $"{p.BrandName} {p.Name} ({p.ModelNumber})"
            })
            .ToList();
    }

    // Loads only approved customer products for the service request form.
    private async Task LoadApprovedProductsAsync(
        CreateCustomerServiceRequestViewModel model,
        int customerId)
    {
        var products = await _context.ProductRegistrations
            .Where(r =>
                r.CustomerId == customerId &&
                r.Status == RegistrationStatus.Approved)
            .OrderBy(r => r.Product.Name)
            .Select(r => new
            {
                r.ProductRegistrationId,
                ProductName = r.Product.Name,
                BrandName = r.Product.Brand.Name,
                r.SerialNumber
            })
            .ToListAsync();

        model.AvailableProducts = products
            .Select(p => new SelectListItem
            {
                Value = p.ProductRegistrationId.ToString(),
                Text = $"{p.BrandName} {p.ProductName} · {p.SerialNumber}"
            })
            .ToList();
    }

    private Task<ApplicationUser?> GetCustomerAsync()
    {
        return _userManager.GetUserAsync(User);
    }
}
