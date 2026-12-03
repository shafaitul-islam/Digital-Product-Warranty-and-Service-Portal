// Purpose: Shows a public page when someone scans a warranty QR code.
using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DWS.Web.UI.Controllers;

// Anyone with a warranty QR code can check the public warranty details.
[AllowAnonymous]
public sealed class WarrantyController : Controller
{
    private readonly ApplicationDbContext _context;

    public WarrantyController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /warranty/verify/{token}
    [HttpGet("/warranty/verify/{token}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Verify(
        string token,
        CancellationToken cancellationToken)
    {
        // Reject tokens that do not match the format created by the app.
        if (!Guid.TryParseExact(token, "N", out _))
        {
            return View(new WarrantyVerificationViewModel());
        }

        var warranty = await _context.Warranties
            .AsNoTracking()
            .Include(item => item.ProductRegistration)
                .ThenInclude(registration => registration.Product)
                    .ThenInclude(product => product.Brand)
            .FirstOrDefaultAsync(
                item => item.QrCodeToken == token,
                cancellationToken);

        if (warranty == null)
        {
            return View(new WarrantyVerificationViewModel());
        }

        var registration = warranty.ProductRegistration;
        var today = DateTime.UtcNow.Date;

        // Checks the registration, activation flag and warranty dates.
        var status = !warranty.IsActive
            ? "Disabled"
            : registration.Status != RegistrationStatus.Approved
                ? "Registration not approved"
                : warranty.StartDate.Date > today
                    ? "Not yet active"
                    : warranty.EndDate.Date < today
                        ? "Expired"
                        : "Valid";

        var model = new WarrantyVerificationViewModel
        {
            IsFound = true,
            IsValid = status == "Valid",
            Status = status,
            BrandName = registration.Product.Brand?.Name ?? string.Empty,
            ProductName = registration.Product.Name,
            ModelNumber = registration.Product.ModelNumber,
            SerialNumber = registration.SerialNumber,
            PurchaseDate = registration.PurchaseDate,
            WarrantyStartDate = warranty.StartDate,
            WarrantyEndDate = warranty.EndDate,
            DurationInMonths = warranty.DurationInMonths,
            VerifiedAtUtc = DateTime.UtcNow
        };

        return View(model);
    }
}
