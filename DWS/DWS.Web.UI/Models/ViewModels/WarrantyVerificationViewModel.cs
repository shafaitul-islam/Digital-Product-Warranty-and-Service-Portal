// Purpose: Holds the public information shown after a warranty QR scan.
namespace DWS.Web.UI.Models.ViewModels;

public sealed class WarrantyVerificationViewModel
{
    // False means the token did not match a warranty record.
    public bool IsFound { get; set; }

    // True only when the warranty is approved, active and within its dates.
    public bool IsValid { get; set; }

    public string Status { get; set; } = "Not found";
    public string BrandName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime? PurchaseDate { get; set; }
    public DateTime? WarrantyStartDate { get; set; }
    public DateTime? WarrantyEndDate { get; set; }
    public int? DurationInMonths { get; set; }
    public DateTime VerifiedAtUtc { get; set; }
}
