namespace DWS.Entities.Enums;

/// <summary>
/// Tracks the lifecycle of one payment attempt.
/// </summary>
public enum PaymentStatus
{
    Pending = 1,
    Success = 2,
    Failed = 3,
    Cancelled = 4,
    Refunded = 5
}
