# API quick reference

| Method | Route | Purpose |
|---|---|---|
| GET | /health | Liveness |
| GET | /api/config/public | Publishable key for browser demo |
| POST | /api/payments | Create PaymentIntent |
| GET | /api/payments | List recent local payments |
| GET | /api/payments/{localGuid} | Get payment and refunds |
| POST | /api/payments/{paymentIntentId}/refunds | Full/partial refund |
| GET | /api/disputes?limit=25 | List Stripe disputes and local snapshots |
| POST | /api/disputes/{disputeId}/evidence | Submit one text evidence field |
| POST | /api/stripe/webhook | Signed Stripe webhook endpoint |
| POST | /api/internal/reconcile | Protected reconciliation endpoint for Function |

Payment creation and refund creation require unique Idempotency-Key headers.
