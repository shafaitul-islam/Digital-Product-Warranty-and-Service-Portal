// Purpose: Checks a warranty token and calculates the current warranty status.
using DWS.DataAccess.Context;
using DWS.Entities.Enums;
using DWS.Facade.Interfaces;
using DWS.Facade.Models;
using Microsoft.EntityFrameworkCore;

namespace DWS.Facade.Services;

public sealed class WarrantyVerificationFacade : IWarrantyVerificationFacade
{
    private readonly ApplicationDbContext _context;

    public WarrantyVerificationFacade(ApplicationDbContext context)
    {
        _context = context;
    }

    // Returns null when the token is malformed or no warranty matches it.
    public async Task<WarrantyVerificationResult?> VerifyAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        // Warranty tokens are GUID values stored in the 32-character N format.
        if (!Guid.TryParseExact(token, "N", out var parsedToken))
        {
            return null;
        }

        // Normalize the token so uppercase and lowercase QR URL variants resolve identically.
        var normalizedToken = parsedToken.ToString("N");

        var warranty = await _context.Warranties
            .AsNoTracking()
            .Include(item => item.ProductRegistration)
                .ThenInclude(registration => registration.Product)
                    .ThenInclude(product => product.Brand)
            .FirstOrDefaultAsync(
                item => item.QrCodeToken == normalizedToken,
                cancellationToken);

        if (warranty == null)
        {
            return null;
        }

        var registration = warranty.ProductRegistration;
        var today = DateTime.UtcNow.Date;

        // Only an approved, active warranty inside its date range is valid.
        var status = !warranty.IsActive
            ? "Disabled"
            : registration.Status != RegistrationStatus.Approved
                ? "Registration not approved"
                : warranty.StartDate.Date > today
                    ? "Not yet active"
                    : warranty.EndDate.Date < today
                        ? "Expired"
                        : "Valid";

        return new WarrantyVerificationResult
        {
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
    }
}
