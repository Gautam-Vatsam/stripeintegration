using PaymentPlatform.Api.Services;
using Stripe;

namespace PaymentPlatform.Api.Endpoints;

public static class StripeWebhookEndpoint
{
    public static IEndpointRouteBuilder MapStripeWebhookEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/stripe/webhook", async (
            HttpRequest request,
            IConfiguration configuration,
            StripeWebhookProcessor processor,
            CancellationToken ct) =>
        {
            var webhookSecret = configuration["Stripe:WebhookSecret"];
            var signature = request.Headers["Stripe-Signature"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(webhookSecret) || webhookSecret.Contains("REPLACE", StringComparison.OrdinalIgnoreCase))
                return (IResult)Results.Problem("Stripe webhook signing secret is not configured.", statusCode: 503);
            if (string.IsNullOrWhiteSpace(signature))
                return (IResult)Results.BadRequest(new { error = "Missing Stripe-Signature header." });

            using var reader = new StreamReader(request.Body);
            var json = await reader.ReadToEndAsync(ct);
            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, signature, webhookSecret);
            }
            catch (StripeException)
            {
                return (IResult)Results.BadRequest(new { error = "Invalid Stripe webhook signature." });
            }

            var processed = await processor.ProcessAsync(stripeEvent, ct);
            return (IResult)Results.Ok(new { received = true, duplicate = !processed });
        })
        .WithTags("Stripe Webhooks")
        .WithName("ReceiveStripeWebhook");
        return app;
    }
}