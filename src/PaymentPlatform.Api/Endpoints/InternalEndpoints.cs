using System.Security.Cryptography;
using System.Text;
using PaymentPlatform.Api.Services;

namespace PaymentPlatform.Api.Endpoints;

public static class InternalEndpoints
{
    public static IEndpointRouteBuilder MapInternalEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/internal/reconcile", async (
            HttpContext context,
            IConfiguration configuration,
            StripePaymentService payments,
            CancellationToken ct) =>
        {
            var expected = configuration["InternalApi:ReconciliationToken"] ?? string.Empty;
            var supplied = context.Request.Headers["X-Internal-Token"].FirstOrDefault() ?? string.Empty;
            if (expected.Length < 32 || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied)))
                return (IResult)Results.Unauthorized();

            var updated = await payments.ReconcileProcessingPaymentsAsync(ct);
            return (IResult)Results.Ok(new { reconciled = updated });
        })
        .WithTags("Internal")
        .WithName("ReconcileProcessingPayments");
        return app;
    }
}