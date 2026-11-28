using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Contracts;
using PaymentPlatform.Api.Data;
using PaymentPlatform.Api.Services;

namespace PaymentPlatform.Api.Endpoints;

public static class DisputeEndpoints
{
    public static IEndpointRouteBuilder MapDisputeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/disputes").WithTags("Disputes / Chargebacks");

        group.MapGet("/", async (
            long? limit,
            StripePaymentService payments,
            PaymentDbContext db,
            CancellationToken ct) =>
        {
            var stripeDisputes = await payments.ListDisputesAsync(limit ?? 25, ct);
            var local = await db.Disputes.AsNoTracking()
                .OrderByDescending(x => x.UpdatedAtUtc).ToListAsync(ct);

            return Results.Ok(new
            {
                stripe = stripeDisputes.Select(x => new
                {
                    x.Id, x.Amount, x.Currency, x.Status, x.Reason, x.ChargeId, x.Created
                }),
                storedEvents = local
            });
        }).WithName("ListDisputes");

        group.MapPost("/{disputeId}/evidence", async (
            string disputeId,
            SubmitDisputeEvidenceRequest request,
            StripePaymentService payments,
            CancellationToken ct) =>
        {
            var updated = await payments.SubmitDisputeEvidenceAsync(disputeId, request.EvidenceText, ct);
            return Results.Ok(new { updated.Id, updated.Status, message = "Evidence text submitted to Stripe Test Mode." });
        }).WithName("SubmitDisputeEvidence");

        return app;
    }
}