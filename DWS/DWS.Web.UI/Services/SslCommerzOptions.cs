namespace DWS.Web.UI.Services;

/// <summary>
/// SSLCOMMERZ sandbox settings. Keep credentials in User Secrets or environment variables.
/// </summary>
public class SslCommerzOptions
{
    public const string SectionName = "SslCommerz";
    public string StoreId { get; set; } = string.Empty;
    public string StorePassword { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://sandbox.sslcommerz.com";

    /// <summary>
    /// Public HTTPS URL that SSLCOMMERZ can call.
    /// For local development, set this to the current ngrok HTTPS URL.
    /// </summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
}
