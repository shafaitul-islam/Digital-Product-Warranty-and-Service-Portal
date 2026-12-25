using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace DWS.Web.UI.Services;

/// <summary>
/// Calls the SSLCOMMERZ hosted checkout and transaction validation APIs.
/// This implementation is intentionally restricted to the sandbox host.
/// </summary>
public sealed class SslCommerzGatewayClient
{
    private readonly HttpClient _httpClient;
    private readonly SslCommerzOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SslCommerzGatewayClient(
        HttpClient httpClient,
        IOptions<SslCommerzOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<SslCommerzInitiationResponse?> InitiateAsync(
        IDictionary<string, string> values,
        CancellationToken cancellationToken = default)
    {
        var baseUri = GetSandboxBaseUri();
        using var content = new FormUrlEncodedContent(values);
        using var response = await _httpClient.PostAsync(
            new Uri(baseUri, "gwprocess/v4/api.php"),
            content,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new SslCommerzInitiationResponse
            {
                Status = "FAILED",
                FailedReason = $"Gateway returned HTTP {(int)response.StatusCode}."
            };
        }

        return await response.Content.ReadFromJsonAsync<SslCommerzInitiationResponse>(
            JsonOptions,
            cancellationToken);
    }

    public async Task<SslCommerzValidationResponse?> ValidateAsync(
        string validationId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(validationId))
        {
            return null;
        }

        var baseUri = GetSandboxBaseUri();
        var query = string.Join("&", new[]
        {
            "val_id=" + Uri.EscapeDataString(validationId),
            "store_id=" + Uri.EscapeDataString(_options.StoreId),
            "store_passwd=" + Uri.EscapeDataString(_options.StorePassword),
            "format=json"
        });

        using var response = await _httpClient.GetAsync(
            new Uri(baseUri, "validator/api/validationserverAPI.php?" + query),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<SslCommerzValidationResponse>(
            JsonOptions,
            cancellationToken);
    }

    private Uri GetSandboxBaseUri()
    {
        if (string.IsNullOrWhiteSpace(_options.StoreId) ||
            string.IsNullOrWhiteSpace(_options.StorePassword))
        {
            throw new InvalidOperationException(
                "SSLCOMMERZ sandbox credentials are not configured. Set SslCommerz:StoreId and SslCommerz:StorePassword.");
        }

        if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(
                baseUri.Host,
                "sandbox.sslcommerz.com",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SSLCOMMERZ BaseUrl must be https://sandbox.sslcommerz.com for this sandbox integration.");
        }

        return new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/");
    }
}

public sealed class SslCommerzInitiationResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("GatewayPageURL")]
    public string? GatewayPageUrl { get; set; }

    [JsonPropertyName("sessionkey")]
    public string? SessionKey { get; set; }

    [JsonPropertyName("failedreason")]
    public string? FailedReason { get; set; }
}

public sealed class SslCommerzValidationResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("tran_id")]
    public string? TransactionId { get; set; }

    [JsonPropertyName("amount")]
    public string? Amount { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }

    [JsonPropertyName("val_id")]
    public string? ValidationId { get; set; }

    [JsonPropertyName("bank_tran_id")]
    public string? BankTransactionId { get; set; }

    [JsonPropertyName("card_type")]
    public string? CardType { get; set; }

    [JsonPropertyName("risk_level")]
    public string? RiskLevel { get; set; }

    [JsonPropertyName("APIConnect")]
    public string? ApiConnect { get; set; }
}
