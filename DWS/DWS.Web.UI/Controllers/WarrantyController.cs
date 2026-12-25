// Purpose: Shows a public page when someone scans a warranty QR code.
using DWS.Facade.Interfaces;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DWS.Web.UI.Controllers;

// Anyone with a warranty QR code can check the public warranty details.
[AllowAnonymous]
public sealed class WarrantyController : Controller
{
    private readonly IWarrantyVerificationFacade _warrantyVerifier;

    public WarrantyController(IWarrantyVerificationFacade warrantyVerifier)
    {
        _warrantyVerifier = warrantyVerifier;
    }

    // GET: /warranty/verify/{token}
    [HttpGet("/warranty/verify/{token}")]
    [EnableRateLimiting("warranty-verification")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Verify(
        string token,
        CancellationToken cancellationToken)
    {
        var result = await _warrantyVerifier.VerifyAsync(token, cancellationToken);

        if (result == null)
        {
            return View(new WarrantyVerificationViewModel());
        }

        // Maps the shared business result to the public page model.
        var model = new WarrantyVerificationViewModel
        {
            IsFound = true,
            IsValid = result.IsValid,
            Status = result.Status,
            BrandName = result.BrandName,
            ProductName = result.ProductName,
            ModelNumber = result.ModelNumber,
            SerialNumber = result.SerialNumber,
            PurchaseDate = result.PurchaseDate,
            WarrantyStartDate = result.WarrantyStartDate,
            WarrantyEndDate = result.WarrantyEndDate,
            DurationInMonths = result.DurationInMonths,
            VerifiedAtUtc = result.VerifiedAtUtc
        };

        return View(model);
    }
}
