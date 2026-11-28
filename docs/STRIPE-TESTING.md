# Stripe Test Mode workflow

1. Create a Stripe account and enable Test Mode.
2. Put your test secret key (sk_test_...) and test publishable key (pk_test_...) in User Secrets or Key Vault.
3. Run the API and open the root page for the test payment form.
4. In another terminal run:

\`\`\`bash
stripe login
stripe listen --forward-to http://localhost:5000/api/stripe/webhook
\`\`\`

5. Copy the whsec value printed by Stripe CLI into User Secrets as Stripe:WebhookSecret, then restart the API.
6. Use Stripe's published test card numbers. Never use real card data.
7. Check GET /api/payments and the Stripe test dashboard.

## Create a PaymentIntent

The API amount is in minor units, e.g. 1000 = GBP 10.00.

\`\`\`http
POST /api/payments
Content-Type: application/json
Idempotency-Key: demo-payment-001

{
  "amount": 1000,
  "currency": "gbp",
  "description": "Portfolio test payment",
  "receiptEmail": "demo@example.com"
}
\`\`\`

The response includes the PaymentIntent ID and client secret for Stripe.js. Never log the client secret.

## Full or partial refund

\`\`\`http
POST /api/payments/pi_TEST_ID/refunds
Content-Type: application/json
Idempotency-Key: demo-refund-001

{
  "amount": null,
  "reason": "Customer requested refund"
}
\`\`\`

For a partial refund, supply a positive amount in minor units. A refund is limited by the remaining amount tracked by this sample and is also validated by Stripe.

## Disputes

- GET /api/disputes?limit=25 lists Stripe disputes and local event snapshots.
- POST /api/disputes/dp_TEST_ID/evidence submits a single evidenceText field.

Actual dispute workflows may need structured evidence, supporting files, deadlines, review/approval, and human intervention. Confirm supported test dispute flows in your account.

## Webhooks handled

- payment_intent.succeeded
- payment_intent.payment_failed
- payment_intent.processing
- payment_intent.canceled
- charge.dispute.created
- charge.dispute.updated
- charge.dispute.closed

The webhook endpoint verifies signatures and stores event IDs for duplicate-delivery protection.
