using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Contracts;
using PaymentPlatform.Api.Data;
using PaymentPlatform.Api.Models;
using Stripe;

namespace PaymentPlatform.Api.Services;

public sealed class StripePaymentService(StripeClient stripeClient, PaymentDbContext db, IConfiguration configuration)
{
    public async Task<PaymentIntent> CreatePaymentIntentAsync(CreatePaymentRequest request, string idempotencyKey, CancellationToken ct)
    {
        EnsureTestMode();
        var currency = request.Currency.Trim().ToLowerInvariant();
        if (request.Amount <= 0 || request.Amount > 100_000_000)
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "Amount must be positive and no greater than 100,000,000 minor units.");
        if (currency.Length != 3 || !currency.All(char.IsLetter))
            throw new ArgumentException("Currency must be a three-letter ISO currency code.");
        ValidateIdempotencyKey(idempotencyKey);

        var intent = await new PaymentIntentService(stripeClient).CreateAsync(new PaymentIntentCreateOptions
        {
            Amount = request.Amount,
            Currency = currency,
            Description = request.Description,
            ReceiptEmail = request.ReceiptEmail,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true }
        }, new RequestOptions { IdempotencyKey = idempotencyKey }, ct);

        // Stripe may return the original object when the same idempotency key is retried.
        var existing = await db.Payments.SingleOrDefaultAsync(x => x.StripePaymentIntentId == intent.Id, ct);
        if (existing is null)
        {
            db.Payments.Add(new PaymentPlatform.Api.Models.PaymentRecord
            {
                StripePaymentIntentId = intent.Id,
                Amount = request.Amount,
                Currency = currency,
                Status = intent.Status,
                Description = request.Description,
                CustomerEmail = request.ReceiptEmail
            });
            await db.SaveChangesAsync(ct);
        }
        return intent;
    }

    public async Task<Refund> CreateRefundAsync(string paymentIntentId, CreateRefundRequest request, string idempotencyKey, CancellationToken ct)
    {
        EnsureTestMode();
        ValidateIdempotencyKey(idempotencyKey);
        var payment = await db.Payments.Include(x => x.Refunds)
            .SingleOrDefaultAsync(x => x.StripePaymentIntentId == paymentIntentId, ct)
            ?? throw new KeyNotFoundException("Payment was not found in this demonstration database.");

        if (!string.Equals(payment.Status, "succeeded", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Only succeeded payments can be refunded.");

        var alreadyRefunded = payment.Refunds.Where(x => x.Status is "succeeded" or "pending").Sum(x => x.Amount);
        var refundAmount = request.Amount ?? (payment.Amount - alreadyRefunded);
        if (refundAmount <= 0 || refundAmount > payment.Amount - alreadyRefunded)
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "Refund amount exceeds the remaining refundable amount.");

        var refund = await new RefundService(stripeClient).CreateAsync(new RefundCreateOptions
        {
            PaymentIntent = paymentIntentId,
            Amount = refundAmount
        }, new RequestOptions { IdempotencyKey = idempotencyKey }, ct);

        var existing = await db.Refunds.SingleOrDefaultAsync(x => x.StripeRefundId == refund.Id, ct);
        if (existing is null)
        {
            db.Refunds.Add(new RefundRecord
            {
                PaymentRecordId = payment.Id,
                StripeRefundId = refund.Id,
                Amount = refund.Amount,
                Currency = refund.Currency,
                Status = refund.Status ?? "pending",
                Reason = request.Reason
            });
            await db.SaveChangesAsync(ct);
        }
        return refund;
    }

    public async Task<int> ReconcileProcessingPaymentsAsync(CancellationToken ct)
    {
        EnsureTestMode();
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-5);
        var pending = await db.Payments
            .Where(x => x.Status == "processing" && x.UpdatedAtUtc < cutoff)
            .OrderBy(x => x.UpdatedAtUtc).Take(50).ToListAsync(ct);

        var service = new PaymentIntentService(stripeClient);
        foreach (var record in pending)
        {
            var intent = await service.GetAsync(record.StripePaymentIntentId, cancellationToken: ct);
            record.Status = intent.Status;
            record.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return pending.Count;
    }

    public async Task<IReadOnlyList<Dispute>> ListDisputesAsync(long limit, CancellationToken ct)
    {
        EnsureTestMode();
        var result = await new DisputeService(stripeClient).ListAsync(
            new DisputeListOptions { Limit = Math.Clamp(limit, 1, 100) }, cancellationToken: ct);
        return result.Data;
    }

    public async Task<Dispute> SubmitDisputeEvidenceAsync(string disputeId, string evidenceText, CancellationToken ct)
    {
        EnsureTestMode();
        if (string.IsNullOrWhiteSpace(evidenceText) || evidenceText.Length > 10000)
            throw new ArgumentException("Evidence text is required and must be 10,000 characters or fewer.");

        var options = new DisputeUpdateOptions();
        options.AddExtraParam("evidence[uncategorized_text]", evidenceText);
        options.AddExtraParam("submit", true);
        return await new DisputeService(stripeClient).UpdateAsync(disputeId, options, cancellationToken: ct);
    }

    private void EnsureTestMode()
    {
        var key = configuration["Stripe:SecretKey"] ?? string.Empty;
        if (!key.StartsWith("sk_test_", StringComparison.Ordinal))
            throw new InvalidOperationException("This public demonstration accepts Stripe Test Mode secret keys only (sk_test_...).");
    }

    private static void ValidateIdempotencyKey(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 255)
            throw new ArgumentException("A valid Idempotency-Key header is required.");
    }
}