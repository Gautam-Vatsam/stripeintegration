using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace PaymentPlatform.Functions;

public sealed class PaymentReconciliationTimer(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<PaymentReconciliationTimer> logger)
{
    [Function(nameof(PaymentReconciliationTimer))]
    public async Task Run([TimerTrigger("0 */10 * * * *")] TimerInfo timer, CancellationToken ct)
    {
        var baseUrl = configuration["PaymentApi:BaseUrl"];
        var token = configuration["PaymentApi:InternalToken"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(token))
        {
            logger.LogWarning("PaymentApi:BaseUrl or PaymentApi:InternalToken is missing; reconciliation was skipped.");
            return;
        }

        using var client = httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/api/internal/reconcile");
        request.Headers.Add("X-Internal-Token", token);
        using var response = await client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Reconciliation API returned {StatusCode}: {Body}", response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }
        logger.LogInformation("Payment reconciliation completed: {Body}", body);
    }
}