# Stripe Integration Platform (Demonstration)

A public .NET 8 reference implementation for payments and refunds using **Stripe Test Mode**, Azure SQL, Key Vault, Azure Functions and Twilio SendGrid.

> **Demonstration only.** Not a production payment processor. The API rejects live Stripe secret keys, does not collect or store card numbers, and must not be used for real financial transactions. Never commit credentials or customer data.

## Features

- Stripe PaymentIntent creation with Stripe Elements browser demo.
- Full and partial refunds, with Stripe idempotency keys.
- Stripe dispute/chargeback listing and a sample evidence text submission.
- Signed webhook validation and duplicate event protection.
- SQL persistence of payments, refunds, disputes and processed webhook IDs.
- Optional SendGrid receipt email on successful payment.
- Azure Key Vault using DefaultAzureCredential and Managed Identity.
- Timer-triggered Azure Functions reconciliation worker.
- Swagger API docs and Docker SQL Server for local development.

## Technology

.NET 8, Stripe.net 53.2.0, EF Core SQL Server 8.0.34, Azure.Identity 1.21.0, Azure Key Vault configuration provider 1.5.2, SendGrid 9.29.3, Azure Functions isolated worker 2.52.0.

## Run locally

Prerequisites: .NET 8 SDK, Docker Desktop, a Stripe account in Test Mode, and Stripe CLI.

\`\`\`bash
git clone https://github.com/Gautam-Vatsam/stripeintegration.git
cd stripeintegration
cp .env.example .env
docker compose up -d sql
dotnet restore PaymentPlatform.sln
dotnet run --project src/PaymentPlatform.Api
\`\`\`

On Windows PowerShell, use Copy-Item .env.example .env. Replace the values in .env with your own Stripe **test** keys, webhook signing secret, optional SendGrid key and a local SQL connection string. The API and Functions host read this local file; .env is excluded from Git.

For SQL Server, make sure the password in MSSQL_SA_PASSWORD matches the password in ConnectionStrings__DefaultConnection. The checked-in defaults are dummy local-development values only.

The API creates its demonstration schema on first run because Database:EnsureCreatedOnStartup is true. Open http://localhost:5000 for the payment demo. Swagger is at /swagger in Development.

## Test a payment and webhook

In a second terminal:

\`\`\`bash
stripe login
stripe listen --forward-to http://localhost:5000/api/stripe/webhook
\`\`\`

Copy the generated whsec value into .env as Stripe__WebhookSecret, then restart the API. Use Stripe's published test card numbers, never real card data. Review payment history at GET /api/payments.

To run the Function locally, copy src/PaymentPlatform.Functions/local.settings.json.example to local.settings.json, set AzureWebJobsStorage and the same PaymentApi internal token used by the API. Start the Functions host with Azure Functions Core Tools.

## Azure Key Vault

See docs/AZURE-KEY-VAULT.md. Enable a system-assigned Managed Identity on both App Service and Function App. Give each identity the Key Vault Secrets User role. Set Azure__KeyVault__VaultUri on both apps and create the secret names documented in the guide. The Function should receive only the PaymentApi--InternalToken secret, while the API receives its Stripe, SQL, SendGrid and InternalApi secrets.

## Important boundaries

- This sample is single-tenant and has no user authentication/authorization. Do not expose it publicly as a live API.
- Dispute evidence is limited to a single text field. A complete operational dispute workflow needs structured evidence, file uploads, deadline tracking, authorization and human review.
- The Function calls an internal API guarded by a shared demonstration token. Use Entra ID workload identity and private networking for a production architecture.
- Database initialization uses EnsureCreated for demonstration convenience, not reviewed EF migrations.
- Email is optional. If SendGrid is not configured, receipt delivery is skipped.
- Source code has been committed, but a local build, automated tests and Stripe Test Mode end-to-end verification still need to be run.

## Guides

- docs/ARCHITECTURE.md
- docs/API-EXAMPLES.md
- docs/STRIPE-TESTING.md
- docs/AZURE-KEY-VAULT.md
- docs/SECURITY.md
