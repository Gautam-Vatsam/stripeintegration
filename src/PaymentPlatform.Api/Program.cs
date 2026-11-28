using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Data;
using PaymentPlatform.Api.Endpoints;
using PaymentPlatform.Api.Services;
using Stripe;

LoadDotEnv();
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

var vaultUri = builder.Configuration["Azure:KeyVault:VaultUri"];
if (!string.IsNullOrWhiteSpace(vaultUri))
    builder.Configuration.AddAzureKeyVault(new Uri(vaultUri), new DefaultAzureCredential());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

builder.Services.AddDbContext<PaymentDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var key = config["Stripe:SecretKey"];
    return new StripeClient(string.IsNullOrWhiteSpace(key) ? "sk_test_REPLACE_ME" : key);
});
builder.Services.AddScoped<StripePaymentService>();
builder.Services.AddScoped<StripeWebhookProcessor>();
builder.Services.AddSingleton<IEmailSender, SendGridEmailSender>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:EnsureCreatedOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await db.Database.EnsureCreatedAsync();
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", mode = "Stripe Test Mode demonstration" }));
app.MapGet("/api/config/public", (IConfiguration config) =>
{
    var key = config["Stripe:PublishableKey"];
    if (string.IsNullOrWhiteSpace(key) || !key.StartsWith("pk_test_", StringComparison.Ordinal))
        return (IResult)Results.Problem("A Stripe Test Mode publishable key (pk_test_...) must be configured.", statusCode: 503);
    return (IResult)Results.Ok(new { publishableKey = key });
});
app.MapPaymentEndpoints();
app.MapDisputeEndpoints();
app.MapStripeWebhookEndpoint();
app.MapInternalEndpoints();
app.Run();

static void LoadDotEnv()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null)
    {
        var path = Path.Combine(directory.FullName, ".env");
        if (System.IO.File.Exists(path))
        {
            foreach (var raw in System.IO.File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;
                var separator = line.IndexOf('=');
                if (separator <= 0) continue;
                var name = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim().Trim('"').Trim('\'');
                if (!string.IsNullOrWhiteSpace(name) && Environment.GetEnvironmentVariable(name) is null)
                    Environment.SetEnvironmentVariable(name, value);
            }
            return;
        }
        directory = directory.Parent;
    }
}

public partial class Program { }