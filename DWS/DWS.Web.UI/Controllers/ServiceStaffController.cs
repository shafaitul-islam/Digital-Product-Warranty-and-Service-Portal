// Purpose: Provides a secure workspace for service staff and their assigned requests.

using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Entities.Models;
using DWS.Framework.Constants;
using DWS.Framework.Validation;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DWS.Web.UI.Controllers;

// Only active users with the Service Staff role can enter this portal.
[Authorize(Roles = UserRoles.ServiceStaff)]
public class ServiceStaffController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ServiceStaffController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Shows only the service requests assigned to the signed-in staff member.
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var requests = await _context.ServiceRequests
            .AsNoTracking()
            .Where(request => request.AssignedStaffId == staff.Id)
            .OrderByDescending(request => request.RequestDate)
            .Select(request => new ServiceStaffRequestItemViewModel
            {
                ServiceRequestId = request.ServiceRequestId,
                IssueTitle = request.IssueTitle,
                ProductName = request.ProductRegistration.Product.Name,
                ModelNumber = request.ProductRegistration.Product.ModelNumber,
                SerialNumber = request.ProductRegistration.SerialNumber,
                CustomerName = request.ProductRegistration.Customer.FullName,
                RequestDate = request.RequestDate,
                Status = request.Status.ToString(),
                StaffNotes = request.StaffNotes
            })
            .ToListAsync();

        var model = new ServiceStaffDashboardViewModel
        {
            StaffName = staff.FullName,
            TotalAssigned = requests.Count,
            AwaitingWork = requests.Count(request =>
                request.Status == ServiceRequestStatus.Assigned.ToString()),
            InProgress = requests.Count(request =>
                request.Status == ServiceRequestStatus.InProgress.ToString()),
            Completed = requests.Count(request =>
                request.Status == ServiceRequestStatus.Completed.ToString()),
            Requests = requests
        };

        return View(model);
    }

    // Shows details only when the request belongs to the signed-in staff member.
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Where(item =>
                item.ServiceRequestId == id &&
                item.AssignedStaffId == staff.Id)
            .Select(item => new ServiceStaffRequestDetailsViewModel
            {
                ServiceRequestId = item.ServiceRequestId,
                IssueTitle = item.IssueTitle,
                IssueDescription = item.IssueDescription,
                CustomerNotes = item.CustomerNotes ?? string.Empty,
                AdminRemarks = item.AdminRemarks ?? string.Empty,
                StaffNotes = item.StaffNotes ?? string.Empty,
                Status = item.Status.ToString(),
                IsPhysicalDamage = item.IsPhysicalDamage,
                ServiceCharge = item.ServiceCharge,
                FinalServiceCharge = item.FinalServiceCharge,
                RequestDate = item.RequestDate,
                AssignedAt = item.AssignedAt,
                CompletedAt = item.CompletedAt,
                CustomerName = item.ProductRegistration.Customer.FullName,
                CustomerEmail = item.ProductRegistration.Customer.Email ?? string.Empty,
                ProductName = item.ProductRegistration.Product.Name,
                BrandName = item.ProductRegistration.Product.Brand.Name,
                ModelNumber = item.ProductRegistration.Product.ModelNumber,
                SerialNumber = item.ProductRegistration.SerialNumber,
                WarrantyStartDate = _context.Warranties
                    .Where(w => w.ProductRegistrationId == item.ProductRegistrationId)
                    .Select(w => (DateTime?)w.StartDate)
                    .FirstOrDefault(),
                WarrantyEndDate = _context.Warranties
                    .Where(w => w.ProductRegistrationId == item.ProductRegistrationId)
                    .Select(w => (DateTime?)w.EndDate)
                    .FirstOrDefault(),
                HasActiveWarranty = _context.Warranties.Any(w =>
                    w.ProductRegistrationId == item.ProductRegistrationId &&
                    w.IsActive &&
                    w.StartDate <= DateTime.UtcNow.Date &&
                    w.EndDate >= DateTime.UtcNow.Date)
            })
            .FirstOrDefaultAsync();

        if (request == null)
        {
            return NotFound();
        }

        request.TotalPaid = await _context.Payments
            .Where(payment => payment.ServiceRequestId == id &&
                              payment.Status == PaymentStatus.Success)
            .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;
        request.RemainingAmount =
            (request.FinalServiceCharge ?? request.ServiceCharge) - request.TotalPaid;

        request.History = await _context.ServiceHistories
            .AsNoTracking()
            .Where(history => history.ServiceRequestId == id)
            .OrderByDescending(history => history.UpdatedAt)
            .Select(history => new ServiceStaffHistoryItemViewModel
            {
                PreviousStatus = history.PreviousStatus.HasValue
                    ? history.PreviousStatus.Value.ToString()
                    : null,
                NewStatus = history.NewStatus.ToString(),
                Remarks = history.Remarks,
                UpdatedByName = history.UpdatedBy != null
                    ? history.UpdatedBy.FullName
                    : "System",
                UpdatedAt = history.UpdatedAt
            })
            .ToListAsync();

        return View(request);
    }

    // Loads the status and notes form for an assigned request.
    [HttpGet]
    public async Task<IActionResult> UpdateRequest(int id)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ServiceRequestId == id &&
                item.AssignedStaffId == staff.Id);

        if (request == null)
        {
            return NotFound();
        }

        return View(new UpdateServiceStaffRequestViewModel
        {
            ServiceRequestId = request.ServiceRequestId,
            Status = request.Status,
            StaffNotes = request.StaffNotes
        });
    }

    // Saves a status or work note update for an assigned request.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRequest(
        UpdateServiceStaffRequestViewModel model)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var request = await _context.ServiceRequests
            .Include(item => item.ProductRegistration)
            .FirstOrDefaultAsync(item =>
                item.ServiceRequestId == model.ServiceRequestId &&
                item.AssignedStaffId == staff.Id);

        if (request == null)
        {
            return NotFound();
        }

        var allowedStatuses = new[]
        {
            ServiceRequestStatus.Assigned,
            ServiceRequestStatus.InProgress,
            ServiceRequestStatus.Completed
        };

        if (!ModelState.IsValid ||
            !Enum.IsDefined(typeof(ServiceRequestStatus), model.Status) ||
            !allowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(
                nameof(model.Status),
                "Choose Assigned, In Progress or Completed.");
            return View(model);
        }

        var today = DateTime.UtcNow.Date;
        var hasActiveWarranty = await _context.Warranties.AnyAsync(warranty =>
            warranty.ProductRegistrationId == request.ProductRegistrationId &&
            warranty.IsActive &&
            warranty.StartDate <= today &&
            warranty.EndDate >= today);
        var requiresPaidService = !hasActiveWarranty || request.IsPhysicalDamage;
        var movingWorkForward = request.Status != model.Status &&
            (model.Status is ServiceRequestStatus.InProgress or ServiceRequestStatus.Completed);

        // Paid repairs need an estimate and at least one verified customer payment before work starts.
        if (movingWorkForward &&
            requiresPaidService &&
            request.ServiceCharge <= 0m)
        {
            TempData["ErrorMessage"] =
                "Submit the estimated service charge before starting or completing this paid service.";
            return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
        }

        if (movingWorkForward &&
            request.ServiceCharge > 0m &&
            !await _context.Payments.AnyAsync(payment =>
                payment.ServiceRequestId == request.ServiceRequestId &&
                payment.Status == PaymentStatus.Success))
        {
            TempData["ErrorMessage"] =
                "The customer must make at least one verified full or partial payment before service work can continue.";
            return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
        }

        // Staff can move work forward, but cannot roll a request back.
        var validTransition = request.Status switch
        {
            ServiceRequestStatus.Assigned =>
                model.Status is ServiceRequestStatus.Assigned
                    or ServiceRequestStatus.InProgress,
            ServiceRequestStatus.InProgress =>
                model.Status is ServiceRequestStatus.InProgress
                    or ServiceRequestStatus.Completed,
            ServiceRequestStatus.Completed =>
                model.Status == ServiceRequestStatus.Completed,
            _ => false
        };

        if (!validTransition)
        {
            ModelState.AddModelError(
                nameof(model.Status),
                "A request can move from Assigned to In Progress, then to Completed. It cannot move backwards.");
            return View(model);
        }

        var previousStatus = request.Status;
        var previousNotes = request.StaffNotes ?? string.Empty;
        var updatedNotes = model.StaffNotes?.Trim() ?? string.Empty;

        var statusChanged = previousStatus != model.Status;
        var notesChanged = !string.Equals(
            previousNotes,
            updatedNotes,
            StringComparison.Ordinal);

        if (!statusChanged && !notesChanged)
        {
            TempData["SuccessMessage"] = "There are no changes to save.";
            return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
        }

        request.Status = model.Status;
        request.StaffNotes = string.IsNullOrWhiteSpace(updatedNotes)
            ? null
            : updatedNotes;

        request.CompletedAt = model.Status == ServiceRequestStatus.Completed
            ? request.CompletedAt ?? DateTime.UtcNow
            : null;

        _context.ServiceHistories.Add(new ServiceHistory
        {
            ServiceRequestId = request.ServiceRequestId,
            PreviousStatus = previousStatus,
            NewStatus = request.Status,
            UpdatedById = staff.Id,
            // ServiceHistory.Remarks allows up to 1000 characters.
            Remarks = string.IsNullOrWhiteSpace(request.StaffNotes)
                ? "Updated by service staff."
                : request.StaffNotes[..Math.Min(request.StaffNotes.Length, 1000)],
            UpdatedAt = DateTime.UtcNow
        });

        // Keeps the customer informed when the staff member updates the request.
        var notificationMessage = statusChanged
            ? $"Your service request #{request.ServiceRequestId} is now {request.Status}."
            : $"There is a new work note for your service request #{request.ServiceRequestId}.";

        if (!string.IsNullOrWhiteSpace(request.StaffNotes))
        {
            notificationMessage += $" Staff note: {request.StaffNotes}";
        }

        // Notification messages allow up to 2000 characters.
        if (notificationMessage.Length > 2000)
        {
            notificationMessage = notificationMessage[..2000];
        }

        _context.Notifications.Add(new Notification
        {
            UserId = request.ProductRegistration.CustomerId,
            Title = "Service request update",
            Message = notificationMessage,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Service request updated. The customer has been notified.";
        return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
    }

    // Saves or updates an estimated charge for a request assigned to the signed-in staff member.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetServiceCharge(
        int serviceRequestId,
        decimal serviceCharge)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var request = await _context.ServiceRequests
            .Include(item => item.ProductRegistration)
            .FirstOrDefaultAsync(item =>
                item.ServiceRequestId == serviceRequestId &&
                item.AssignedStaffId == staff.Id);

        if (request == null)
        {
            return NotFound();
        }

        if (request.Status is not (ServiceRequestStatus.Assigned or ServiceRequestStatus.InProgress) ||
            request.FinalServiceCharge.HasValue)
        {
            TempData["ErrorMessage"] =
                "An estimate can only be submitted while the request is assigned or in progress and before final approval.";
            return RedirectToAction(nameof(Details), new { id = serviceRequestId });
        }

        var hasPendingPayment = await _context.Payments.AnyAsync(payment =>
            payment.ServiceRequestId == serviceRequestId &&
            payment.Status == PaymentStatus.Pending);

        if (hasPendingPayment)
        {
            TempData["ErrorMessage"] =
                "A payment is pending. Wait until it is completed or cancelled before changing the estimate.";
            return RedirectToAction(nameof(Details), new { id = serviceRequestId });
        }

        var today = DateTime.UtcNow.Date;
        var hasActiveWarranty = await _context.Warranties.AnyAsync(warranty =>
            warranty.ProductRegistrationId == request.ProductRegistrationId &&
            warranty.IsActive &&
            warranty.StartDate <= today &&
            warranty.EndDate >= today);
        var requiresPaidService = !hasActiveWarranty || request.IsPhysicalDamage;

        if (!requiresPaidService)
        {
            request.ServiceCharge = 0m;
        }
        else
        {
            if (!MoneyRules.HasAtMostTwoDecimalPlaces(serviceCharge))
            {
                TempData["ErrorMessage"] =
                    "Enter an estimated charge with no more than two decimal places.";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            if (serviceCharge < 10m || serviceCharge > 500000m)
            {
                TempData["ErrorMessage"] =
                    "Enter an estimated charge between BDT 10.00 and BDT 500,000.00.";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            var alreadyPaid = await _context.Payments
                .Where(payment => payment.ServiceRequestId == serviceRequestId &&
                                  payment.Status == PaymentStatus.Success)
                .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;

            if (serviceCharge < alreadyPaid)
            {
                TempData["ErrorMessage"] =
                    $"The estimate cannot be lower than the amount already paid (BDT {alreadyPaid:N2}).";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            request.ServiceCharge = serviceCharge;
        }

        _context.ServiceHistories.Add(new ServiceHistory
        {
            ServiceRequestId = request.ServiceRequestId,
            PreviousStatus = request.Status,
            NewStatus = request.Status,
            UpdatedById = staff.Id,
            Remarks = requiresPaidService
                ? $"Service staff submitted an estimated charge of BDT {request.ServiceCharge:N2}. This is not the final charge."
                : "Service staff confirmed that the request is covered by the active warranty.",
            UpdatedAt = DateTime.UtcNow
        });

        _context.Notifications.Add(new Notification
        {
            UserId = request.ProductRegistration.CustomerId,
            Title = "Service estimate updated",
            Message = requiresPaidService
                ? $"Service staff submitted an estimated charge of BDT {request.ServiceCharge:N2} for request #{serviceRequestId}. This is not the final charge. You can pay in full or in part from your service requests page."
                : $"Request #{serviceRequestId} is covered by the active warranty. No service charge is required.",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = requiresPaidService
            ? "Estimated service charge saved. The customer can now make a full or partial payment."
            : "This request is covered by warranty. No service charge is required.";

        return RedirectToAction(nameof(Details), new { id = serviceRequestId });
    }

    private Task<ApplicationUser?> GetCurrentStaffAsync()
    {
        return _userManager.GetUserAsync(User);
    }
}
