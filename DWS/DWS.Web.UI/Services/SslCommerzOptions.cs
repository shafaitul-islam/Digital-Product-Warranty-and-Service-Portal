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
    /// Public HTTPS base URL that SSLCOMMERZ can call for payment callbacks.
    /// Use the deployed website URL when hosted; use an HTTPS tunnel only for local testing.
    /// </summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
}
