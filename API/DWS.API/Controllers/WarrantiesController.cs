// Purpose: Provides public warranty checks using the QR token.
using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DWS.API.Controllers;

// Exposes read-only warranty verification endpoints.
[ApiController]
[AllowAnonymous]
[Route("api/warranties")]
public sealed class WarrantiesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public WarrantiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /api/warranties/verify/{token}
    // Returns only product and warranty details that are safe to show publicly.
    [HttpGet("verify/{token}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [ProducesResponseType<WarrantyVerificationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WarrantyVerificationResponse>> Verify(
        string token,
        CancellationToken cancellationToken)
    {
        // Warranty tokens are GUID values stored in the 32-character N format.
        if (!Guid.TryParseExact(token, "N", out _))
        {
            return NotFound();
        }

        var warranty = await _context.Warranties
            .AsNoTracking()
            .Include(item => item.ProductRegistration)
                .ThenInclude(registration => registration.Product)
                    .ThenInclude(product => product.Brand)
            .FirstOrDefaultAsync(
                item => item.QrCodeToken == token,
                cancellationToken);

        // Do not reveal whether an invalid token belongs to another record.
        if (warranty == null)
        {
            return NotFound();
        }

        var today = DateTime.UtcNow.Date;
        var registration = warranty.ProductRegistration;

        // A warranty is valid only when it is approved, active and within dates.
        var status = !warranty.IsActive
            ? "Disabled"
            : registration.Status != RegistrationStatus.Approved
                ? "Registration not approved"
                : warranty.StartDate.Date > today
                    ? "Not yet active"
                    : warranty.EndDate.Date < today
                        ? "Expired"
                        : "Valid";

        var response = new WarrantyVerificationResponse
        {
            IsValid = status == "Valid",
            Status = status,
            BrandName = registration.Product.Brand?.Name ?? string.Empty,
            ProductName = registration.Product.Name,
            ModelNumber = registration.Product.ModelNumber,
            SerialNumber = registration.SerialNumber,
            PurchaseDate = DateOnly.FromDateTime(registration.PurchaseDate),
            WarrantyStartDate = DateOnly.FromDateTime(warranty.StartDate),
            WarrantyEndDate = DateOnly.FromDateTime(warranty.EndDate),
            DurationInMonths = warranty.DurationInMonths,
            VerifiedAtUtc = DateTime.UtcNow
        };

        return Ok(response);
    }
}

// Keeps the public API response separate from database entities.
public sealed class WarrantyVerificationResponse
{
    public bool IsValid { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateOnly PurchaseDate { get; set; }
    public DateOnly WarrantyStartDate { get; set; }
    public DateOnly WarrantyEndDate { get; set; }
    public int DurationInMonths { get; set; }
    public DateTime VerifiedAtUtc { get; set; }
}
