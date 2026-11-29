// Purpose: Shows the service requests assigned to the signed-in staff member.
using DWS.DataAccess.Context;
using DWS.Entities.Models;
using DWS.Entities.Enums;
using DWS.Framework.Constants;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DWS.Web.UI.Controllers;

[Authorize(Roles = UserRoles.ServiceStaff)]
// Defines the ServiceStaffController type.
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

    [HttpGet]
    // Gets or shows dashboard.
    public async Task<IActionResult> Dashboard()
    {
        var userIdValue = _userManager.GetUserId(User);
        if (!int.TryParse(userIdValue, out var staffId))
        {
            return Forbid();
        }

        var staff = await _userManager.FindByIdAsync(userIdValue!);
        if (staff == null || !staff.IsActive)
        {
            return Forbid();
        }

        var requests = await _context.ServiceRequests
            .AsNoTracking()
            .Where(request => request.AssignedStaffId == staffId)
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
            AwaitingWork = requests.Count(request => request.Status == ServiceRequestStatus.Assigned.ToString()),
            InProgress = requests.Count(request => request.Status == ServiceRequestStatus.InProgress.ToString()),
            Completed = requests.Count(request => request.Status == ServiceRequestStatus.Completed.ToString()),
            Requests = requests
        };

        return View(model);
    }
}
