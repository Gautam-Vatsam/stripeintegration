# Security boundaries

This is educational sample code, not a production payment service or PCI compliance certification.

- This public demo accepts Stripe secret keys beginning with sk_test_ only. Do not remove this guard or insert live keys.
- Stripe Elements collects card data directly with Stripe. The API must never receive or store PAN, CVC, PIN, or magnetic-stripe data.
- Never commit real API keys, webhook secrets, database credentials, access tokens, customer PII, or production exports.
- .env, local Functions settings and user-specific config are git-ignored. Checked-in examples contain placeholders only.
- Verify webhook signatures against the unmodified request body.
- Persist webhook event IDs and make duplicate delivery processing idempotent.
- Use unique Idempotency-Key values for payment and refund POST requests.
- This sample has no user authentication/authorization and is single-tenant. Add authorization and resource ownership checks before exposing payment data in a multi-user deployment.
- The internal reconciliation endpoint uses a shared token for demonstration. In production use Microsoft Entra workload identity / Managed Identity, APIM or private networking, rate limiting and stronger access controls.
- Do not log PaymentIntent client secrets, credentials, webhook signatures, raw card data or full customer payloads.
- Configure TLS, CORS allowlists, alerting, retention, backups, least-privilege SQL access and secure operations before any real deployment.
- Chargeback evidence has real operational consequences. Require responsible human review, verify supporting documents and respect provider deadlines.
