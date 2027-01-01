// Purpose: Holds the public result returned by the warranty verification business service.
namespace DWS.Facade.Models;

public sealed class WarrantyVerificationResult
{
    public bool IsValid { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime WarrantyStartDate { get; set; }
    public DateTime WarrantyEndDate { get; set; }
    public int DurationInMonths { get; set; }
    public DateTime VerifiedAtUtc { get; set; }
}
