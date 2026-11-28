# Architecture

- **ASP.NET Core API** exposes PaymentIntent creation, payment queries, refunds, dispute evidence submission and Stripe webhook ingress.
- **Stripe.net** sends server-side requests using a Test Mode secret.
- **Stripe Elements** collects card details in the browser; raw card data does not pass through this API.
- **Azure SQL / EF Core** stores payment state, refunds, dispute snapshots and processed webhook IDs.
- **Twilio SendGrid** sends a test receipt after a verified payment_intent.succeeded event.
- **Azure Functions isolated worker** invokes an internal reconciliation endpoint every ten minutes.
- **Azure Key Vault** supplies deployment configuration through Managed Identity.

## Payment lifecycle

1. Browser requests a PaymentIntent with a unique idempotency key.
2. API validates amount/currency, creates a Stripe PaymentIntent and stores its ID/state.
3. API returns the client secret to Stripe.js.
4. Stripe Elements confirms the payment directly with Stripe.
5. Stripe sends a signed webhook to the API.
6. API verifies the signature, stores the event ID and updates local payment state.
7. Optional SendGrid receipt is sent after a successful event.

## Refund lifecycle

1. Caller requests a full or partial refund with an idempotency key.
2. API checks local payment status and remaining refundable amount.
3. API creates the refund at Stripe and records its ID/status.
4. Stripe webhooks/reconciliation can be expanded to synchronize subsequent refund status changes.

## Disputes and chargebacks

Stripe dispute events are persisted and a current dispute list is read from Stripe. The demo submits one uncategorized text evidence field. Production dispute workflows require complete structured evidence, file uploads, responsible review, deadlines and access controls.

## Database

Payments, Refunds, Disputes and WebhookEvents tables. Unique indexes protect Stripe resource IDs and webhook event IDs.
