using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Contracts;
using PaymentPlatform.Api.Data;
using PaymentPlatform.Api.Services;

namespace PaymentPlatform.Api.Endpoints;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments").WithTags("Payments");

        group.MapPost("/", async (
            CreatePaymentRequest request,
            HttpContext context,
            StripePaymentService payments,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.Currency))
                return (IResult)Results.BadRequest(new { error = "A positive amount and currency are required." });

            var idempotencyKey = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(idempotencyKey))
                return (IResult)Results.BadRequest(new { error = "Send a unique Idempotency-Key header." });

            var intent = await payments.CreatePaymentIntentAsync(request, idempotencyKey, ct);
            return (IResult)Results.Ok(new
            {
                paymentIntentId = intent.Id,
                clientSecret = intent.ClientSecret,
                status = intent.Status,
                amount = intent.Amount,
                currency = intent.Currency,
                publishableKey = configuration["Stripe:PublishableKey"]
            });
        }).WithName("CreatePaymentIntent");

        group.MapGet("/", async (PaymentDbContext db, CancellationToken ct) =>
        {
            var results = await db.Payments.AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new
                {
                    x.Id, x.StripePaymentIntentId, x.Amount, x.Currency, x.Status,
                    x.Description, x.CustomerEmail, x.CreatedAtUtc, x.UpdatedAtUtc
                })
                .Take(100).ToListAsync(ct);
            return (IResult)Results.Ok(results);
        }).WithName("ListPayments");

        group.MapGet("/{id:guid}", async (Guid id, PaymentDbContext db, CancellationToken ct) =>
        {
            var payment = await db.Payments.AsNoTracking()
                .Include(x => x.Refunds)
                .SingleOrDefaultAsync(x => x.Id == id, ct);
            if (payment is null) return (IResult)Results.NotFound();
            return (IResult)Results.Ok(payment);
        }).WithName("GetPayment");

        group.MapPost("/{paymentIntentId}/refunds", async (
            string paymentIntentId,
            CreateRefundRequest request,
            HttpContext context,
            StripePaymentService payments,
            CancellationToken ct) =>
        {
            var idempotencyKey = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(idempotencyKey))
                return (IResult)Results.BadRequest(new { error = "Send a unique Idempotency-Key header." });

            var refund = await payments.CreateRefundAsync(paymentIntentId, request, idempotencyKey, ct);
            return (IResult)Results.Ok(new { refund.Id, refund.PaymentIntentId, refund.Amount, refund.Currency, refund.Status });
        }).WithName("CreateRefund");

        return app;
    }
}