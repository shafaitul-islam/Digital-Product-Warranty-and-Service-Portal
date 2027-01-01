// Purpose: Provides public warranty checks using the QR token.
using DWS.Facade.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DWS.API.Controllers;

// Exposes read-only warranty verification endpoints.
[ApiController]
[AllowAnonymous]
[Route("api/warranties")]
public sealed class WarrantiesController : ControllerBase
{
    private readonly IWarrantyVerificationFacade _warrantyVerifier;

    public WarrantiesController(IWarrantyVerificationFacade warrantyVerifier)
    {
        _warrantyVerifier = warrantyVerifier;
    }

    // GET: /api/warranties/verify/{token}
    // Returns only product and warranty details that are safe to show publicly.
    [HttpGet("verify/{token}")]
    [EnableRateLimiting("warranty-verification")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [ProducesResponseType(typeof(WarrantyVerificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WarrantyVerificationResponse>> Verify(
        string token,
        CancellationToken cancellationToken)
    {
        var result = await _warrantyVerifier.VerifyAsync(token, cancellationToken);

        // Use the same not-found response for malformed and unknown tokens.
        if (result == null)
        {
            return NotFound();
        }

        return Ok(new WarrantyVerificationResponse
        {
            IsValid = result.IsValid,
            Status = result.Status,
            BrandName = result.BrandName,
            ProductName = result.ProductName,
            ModelNumber = result.ModelNumber,
            SerialNumber = result.SerialNumber,
            PurchaseDate = DateOnly.FromDateTime(result.PurchaseDate),
            WarrantyStartDate = DateOnly.FromDateTime(result.WarrantyStartDate),
            WarrantyEndDate = DateOnly.FromDateTime(result.WarrantyEndDate),
            DurationInMonths = result.DurationInMonths,
            VerifiedAtUtc = result.VerifiedAtUtc
        });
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
