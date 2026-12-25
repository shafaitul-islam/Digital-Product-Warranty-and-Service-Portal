using DWS.Entities.Enums;

namespace DWS.Entities.Models;

/// <summary>
/// Stores one payment attempt for a customer service request.
/// Multiple attempts may exist, but only a validated successful attempt is paid.
/// </summary>
public class Payment
{
    public int PaymentId { get; set; }
    public int ServiceRequestId { get; set; }
    public int CustomerId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BDT";
    public string TransactionId { get; set; } = string.Empty;
    public string? SessionKey { get; set; }
    public string? GatewayPageUrl { get; set; }
    public string? ValidationId { get; set; }
    public string? BankTransactionId { get; set; }
    public string? CardType { get; set; }
    public string? GatewayStatus { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }

    public ServiceRequest ServiceRequest { get; set; } = null!;
    public ApplicationUser Customer { get; set; } = null!;
}
