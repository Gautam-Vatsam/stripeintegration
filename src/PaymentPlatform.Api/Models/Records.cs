namespace PaymentPlatform.Api.Models;

public sealed class PaymentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StripePaymentIntentId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Currency { get; set; } = "gbp";
    public string Status { get; set; } = "created";
    public string? Description { get; set; }
    public string? CustomerEmail { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<RefundRecord> Refunds { get; set; } = new List<RefundRecord>();
}

public sealed class RefundRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaymentRecordId { get; set; }
    public PaymentRecord? Payment { get; set; }
    public string StripeRefundId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Currency { get; set; } = "gbp";
    public string Status { get; set; } = "pending";
    public string? Reason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DisputeRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StripeDisputeId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Currency { get; set; } = "gbp";
    public string Status { get; set; } = "needs_response";
    public string Reason { get; set; } = "unknown";
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WebhookEventRecord
{
    public string Id { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}