namespace PaymentPlatform.Api.Contracts;

public sealed record CreatePaymentRequest(long Amount, string Currency, string? Description, string? ReceiptEmail);
public sealed record CreateRefundRequest(long? Amount, string? Reason);
public sealed record SubmitDisputeEvidenceRequest(string EvidenceText);