# Stripe Integration Platform (Demonstration)

A .NET 8 reference implementation for payment orchestration using **Stripe Test Mode**, Azure SQL, Azure Key Vault, Azure Functions and SendGrid email notifications.

> **Demonstration only.** This repository is not a production payment processor. It must not be used to collect real payments, store card data, or process live financial transactions. The Stripe integration is deliberately configured for test keys. Never commit real API keys, webhook secrets, connection strings, customer data, or certificates.

## Scope

- Create and confirm Stripe PaymentIntents using Stripe's test environment.
- Retrieve payment status and maintain an application-side payment record.
- Request full and partial refunds.
- Demonstrate dispute/chargeback visibility and evidence workflow using Stripe test data where supported by the account/API.
- Verify webhook signatures and persist idempotency records before processing events.
- Send email notifications through Twilio SendGrid.
- Persist payment/refund/dispute/audit records in Azure SQL via EF Core.
- Run asynchronous work through Azure Functions.
- Load secrets locally from .NET User Secrets/environment variables, and in Azure from Key Vault using Managed Identity.

## Repository status

This repository is a starter/reference implementation. Some integrations require external accounts and local verification. No live credentials are included. Build/test status should be confirmed in CI or on a developer machine before deployment.

## Solution layout

```text
src/
  PaymentPlatform.Api/          ASP.NET Core API
  PaymentPlatform.Application/  Use cases and contracts
  PaymentPlatform.Domain/       Domain entities and enums
  PaymentPlatform.Infrastructure/ Stripe, SQL, Key Vault and email adapters
  PaymentPlatform.Functions/    Background processing
tests/
  PaymentPlatform.UnitTests/
  PaymentPlatform.IntegrationTests/
docs/
  ARCHITECTURE.md
  AZURE-DEPLOYMENT.md
  STRIPE-TESTING.md
  SECURITY.md
  API-EXAMPLES.md
```

## Prerequisites

- .NET 8 SDK
- SQL Server / Azure SQL
- Stripe account with Test Mode enabled
- Stripe CLI for local webhook forwarding
- SendGrid account and verified sender (optional for email demo)
- Azure subscription and Key Vault (optional for cloud configuration)

## Local setup

1. Clone this repository.
2. Copy `.env.example` to `.env` for reference only. The application does not automatically load `.env`; use .NET User Secrets or environment variables.
3. Set development secrets with User Secrets:

```bash
dotnet user-secrets init --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:SecretKey" "sk_test_REPLACE_ME" --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:PublishableKey" "pk_test_REPLACE_ME" --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_REPLACE_ME" --project src/PaymentPlatform.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=StripeDemo;Trusted_Connection=True;TrustServerCertificate=True" --project src/PaymentPlatform.Api
```

4. For SendGrid, set `SendGrid:ApiKey` and `SendGrid:FromEmail`. Email is optional in local development.
5. Apply EF Core migrations (after the solution is built and migrations are added):

```bash
dotnet ef database update --project src/PaymentPlatform.Infrastructure --startup-project src/PaymentPlatform.Api
```

6. Run the API:

```bash
dotnet run --project src/PaymentPlatform.Api
```

The exact commands may be adjusted as project implementation evolves; consult each project README.

## Environment variables

.NET maps double underscores to configuration separators:

| Variable | Purpose |
|---|---|
| `Stripe__SecretKey` | Stripe test secret key (server only) |
| `Stripe__PublishableKey` | Stripe test publishable key (safe for browser) |
| `Stripe__WebhookSecret` | Stripe CLI / endpoint signing secret |
| `SendGrid__ApiKey` | SendGrid API key |
| `SendGrid__FromEmail` | Verified sender address |
| `ConnectionStrings__DefaultConnection` | SQL connection string |
| `Azure__KeyVault__VaultUri` | Key Vault URI, e.g. https://my-vault.vault.azure.net/ |

All values in templates are placeholders, not valid credentials.

## Azure Key Vault

In Azure, enable a system-assigned or user-assigned Managed Identity on the App Service / Function App and grant it the **Key Vault Secrets User** role at the vault scope. Configure `Azure:KeyVault:VaultUri`. The application uses `DefaultAzureCredential` and does not require a client secret when Managed Identity is available.

Create secrets with the following names (Key Vault uses double hyphens to represent nested configuration keys):

- `Stripe--SecretKey`
- `Stripe--PublishableKey`
- `Stripe--WebhookSecret`
- `SendGrid--ApiKey`
- `SendGrid--FromEmail`
- `ConnectionStrings--DefaultConnection`

Do not grant write permissions to the runtime identity unless the application genuinely needs to create/update secrets. Rotate credentials and review access periodically.

## Important security choices

- Never accept card numbers or CVC values at this API. Use Stripe-hosted Checkout or Stripe.js/Elements so card data goes directly to Stripe.
- Secret API keys and webhook signing secrets are server-side only.
- Verify Stripe webhook signatures against the raw request body.
- Persist webhook event IDs under a unique constraint and process idempotently.
- Do not trust client-supplied payment status, amount, currency, tenant, or refund state.
- Validate amounts/currency server-side and authorize access to every payment/refund resource.
- Use TLS, least-privilege identities, secure logging, and redaction.
- Do not deploy with Stripe live keys. This project is a public demonstration.

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Azure deployment and Key Vault](docs/AZURE-DEPLOYMENT.md)
- [Stripe test scenarios](docs/STRIPE-TESTING.md)
- [Security notes](docs/SECURITY.md)
- [API examples](docs/API-EXAMPLES.md)
