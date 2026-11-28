# Azure Key Vault and Managed Identity

## Local development

Use .NET User Secrets for the API and environment variables for the Functions host. Do not put credentials in appsettings files or commit local.settings.json.

\`\`\`bash
dotnet user-secrets init --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:PublishableKey" "pk_test_..." --project src/PaymentPlatform.Api
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..." --project src/PaymentPlatform.Api
dotnet user-secrets set "SendGrid:ApiKey" "SG..." --project src/PaymentPlatform.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=StripeDemo;User Id=sa;Password=YOUR_PASSWORD;Encrypt=False;TrustServerCertificate=True" --project src/PaymentPlatform.Api
dotnet user-secrets set "InternalApi:ReconciliationToken" "GENERATE_A_RANDOM_32_PLUS_CHARACTER_TOKEN" --project src/PaymentPlatform.Api
\`\`\`

## Create the vault

Create an Azure Key Vault and use Azure RBAC authorization. Add these secrets:

| Key Vault secret name | .NET configuration key |
|---|---|
| Stripe--SecretKey | Stripe:SecretKey |
| Stripe--PublishableKey | Stripe:PublishableKey |
| Stripe--WebhookSecret | Stripe:WebhookSecret |
| SendGrid--ApiKey | SendGrid:ApiKey |
| SendGrid--FromEmail | SendGrid:FromEmail |
| ConnectionStrings--DefaultConnection | ConnectionStrings:DefaultConnection |
| InternalApi--ReconciliationToken | InternalApi:ReconciliationToken |
| PaymentApi--InternalToken | PaymentApi:InternalToken |

The Key Vault provider maps double hyphens to colons for hierarchical .NET configuration.

## Managed Identity

1. Open the App Service or Function App in Azure Portal.
2. Select **Identity → System assigned → On**, then save.
3. Open Key Vault **Access control (IAM)**.
4. Assign **Key Vault Secrets User** to the App Service identity and Function App identity separately.
5. Configure Azure__KeyVault__VaultUri=https://YOUR-VAULT-NAME.vault.azure.net/ on both apps.
6. Restart the apps after configuration.

The API and Functions app use DefaultAzureCredential; on Azure this uses Managed Identity. Locally it can use Azure CLI or Visual Studio sign-in when a vault URI is configured.

## SQL access and rotation

For Azure SQL, prefer Microsoft Entra authentication with the app's managed identity where practical, and grant only database permissions the app needs. The sample stores a SQL connection string in Key Vault for portability.

Rotate Stripe and SendGrid keys at their providers, update Key Vault secret versions, restart/reload the apps according to your deployment policy, and verify webhook delivery after rotating the webhook signing secret.
