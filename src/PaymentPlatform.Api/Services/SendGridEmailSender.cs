using SendGrid;
using SendGrid.Helpers.Mail;

namespace PaymentPlatform.Api.Services;

public interface IEmailSender
{
    Task SendPaymentReceiptAsync(string recipient, string paymentIntentId, long amount, string currency, CancellationToken ct);
}

public sealed class SendGridEmailSender(IConfiguration configuration, ILogger<SendGridEmailSender> logger) : IEmailSender
{
    public async Task SendPaymentReceiptAsync(string recipient, string paymentIntentId, long amount, string currency, CancellationToken ct)
    {
        var apiKey = configuration["SendGrid:ApiKey"];
        var fromEmail = configuration["SendGrid:FromEmail"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(fromEmail))
        {
            logger.LogInformation("SendGrid is not configured; skipping demo email for {PaymentIntentId}.", paymentIntentId);
            return;
        }

        var client = new SendGridClient(apiKey);
        var from = new EmailAddress(fromEmail, configuration["SendGrid:FromName"] ?? "Payment Platform Demo");
        var to = new EmailAddress(recipient);
        var formattedAmount = $"{amount / 100m:0.00} {currency.ToUpperInvariant()}";
        var message = MailHelper.CreateSingleEmail(
            from, to, "Your test payment succeeded",
            $"Your demonstration payment {paymentIntentId} succeeded for {formattedAmount}. This is a test-mode receipt.",
            $"<p>Your demonstration payment <strong>{paymentIntentId}</strong> succeeded for <strong>{formattedAmount}</strong>.</p><p>This is a Stripe Test Mode demonstration receipt, not a real payment receipt.</p>");

        var response = await client.SendEmailAsync(message, ct);
        if ((int)response.StatusCode >= 400)
            logger.LogWarning("SendGrid returned status {StatusCode} for demo email.", response.StatusCode);
    }
}