using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Data;
using PaymentPlatform.Api.Models;
using Stripe;

namespace PaymentPlatform.Api.Services;

public sealed class StripeWebhookProcessor(
    PaymentDbContext db,
    IEmailSender emailSender,
    ILogger<StripeWebhookProcessor> logger)
{
    public async Task<bool> ProcessAsync(Event stripeEvent, CancellationToken ct)
    {
        string? receiptEmail = null;
        string? paymentIntentIdForReceipt = null;
        long receiptAmount = 0;
        string receiptCurrency = "gbp";

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await db.WebhookEvents.AnyAsync(x => x.Id == stripeEvent.Id, ct))
            return false;

        db.WebhookEvents.Add(new WebhookEventRecord { Id = stripeEvent.Id, EventType = stripeEvent.Type });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            if (await db.WebhookEvents.AsNoTracking().AnyAsync(x => x.Id == stripeEvent.Id, ct))
                return false;
            throw;
        }

        switch (stripeEvent.Type)
        {
            case "payment_intent.succeeded" when stripeEvent.Data.Object is PaymentIntent succeeded:
                await UpdatePaymentAsync(succeeded, ct);
                var payment = await db.Payments.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.StripePaymentIntentId == succeeded.Id, ct);
                receiptEmail = payment?.CustomerEmail;
                paymentIntentIdForReceipt = succeeded.Id;
                receiptAmount = succeeded.Amount;
                receiptCurrency = succeeded.Currency;
                break;

            case "payment_intent.payment_failed" or "payment_intent.processing" or "payment_intent.canceled"
                when stripeEvent.Data.Object is PaymentIntent intent:
                await UpdatePaymentAsync(intent, ct);
                break;

            case "refund.created" or "refund.updated" when stripeEvent.Data.Object is Refund refund:
                var savedRefund = await db.Refunds.SingleOrDefaultAsync(x => x.StripeRefundId == refund.Id, ct);
                if (savedRefund is not null)
                    savedRefund.Status = refund.Status ?? savedRefund.Status;
                break;

            case "charge.dispute.created" or "charge.dispute.updated" or "charge.dispute.closed"
                when stripeEvent.Data.Object is Dispute dispute:
                var existing = await db.Disputes.SingleOrDefaultAsync(x => x.StripeDisputeId == dispute.Id, ct);
                if (existing is null)
                {
                    db.Disputes.Add(new DisputeRecord
                    {
                        StripeDisputeId = dispute.Id,
                        Amount = dispute.Amount,
                        Currency = dispute.Currency,
                        Status = dispute.Status ?? "unknown",
                        Reason = dispute.Reason ?? "unknown"
                    });
                }
                else
                {
                    existing.Status = dispute.Status ?? existing.Status;
                    existing.Amount = dispute.Amount;
                    existing.Currency = dispute.Currency;
                    existing.Reason = dispute.Reason ?? existing.Reason;
                    existing.UpdatedAtUtc = DateTimeOffset.UtcNow;
                }
                break;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        // Send email only after the database transaction commits.
        if (!string.IsNullOrWhiteSpace(receiptEmail) && !string.IsNullOrWhiteSpace(paymentIntentIdForReceipt))
        {
            try
            {
                await emailSender.SendPaymentReceiptAsync(
                    receiptEmail, paymentIntentIdForReceipt, receiptAmount, receiptCurrency, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unable to send demo receipt for {PaymentIntentId}.", paymentIntentIdForReceipt);
            }
        }

        return true;
    }

    private async Task UpdatePaymentAsync(PaymentIntent intent, CancellationToken ct)
    {
        var payment = await db.Payments.SingleOrDefaultAsync(x => x.StripePaymentIntentId == intent.Id, ct);
        if (payment is null)
        {
            // A webhook can arrive before the API request has saved its local row.
            db.Payments.Add(new PaymentPlatform.Api.Models.PaymentRecord
            {
                StripePaymentIntentId = intent.Id,
                Amount = intent.Amount,
                Currency = intent.Currency,
                Status = intent.Status,
                Description = intent.Description,
                CustomerEmail = intent.ReceiptEmail
            });
            return;
        }

        payment.Status = intent.Status;
        payment.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}