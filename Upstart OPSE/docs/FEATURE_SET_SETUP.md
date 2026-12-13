# Feature set setup (Services, Marketplace, Orders, Inbox, Yuta)

## 1. SQL Server

Run against database `UPSTART`:

```text
Scripts/08_Feature_Set_Services_Marketplace_Orders_Inbox.sql
```

This adds `saved_asdraft`, tier `FeaturesJson`, marketplace `INITIAL_QUANTITY`, order Stripe/invoice/cancel/verification columns, inbox pin/escalation columns, and `ORDER_AUDIT_LOG`.

## 2. Configuration

### OpenRouter (Yuta)

**Do not commit API keys.** The key shared in chat should be **rotated** at OpenRouter, then set locally:

```powershell
cd "path\to\Upstart"
dotnet user-secrets init
dotnet user-secrets set "OpenRouter:ApiKey" "sk-or-v1-YOUR_NEW_KEY"
```

Or environment variable: `OpenRouter__ApiKey`.

### Stripe

```powershell
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:PublishableKey" "pk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
```

Webhook endpoint: `POST /api/orders/stripe/webhook`

## 3. API routes

| Area | Routes |
|------|--------|
| Services | `GET /api/services/me`, `POST /api/services` (`savedAsDraft`, 2–4 tiers when publishing) |
| Marketplace | `GET /api/marketplace/items`, `.../low-stock`, `.../running-totals`, `POST .../items` |
| Orders | `GET /api/orders/me`, `POST /api/orders`, cancel, IBFT proof, Stripe checkout, invoice |
| Messages | `GET/POST /api/messages/conversations`, messages, read |
| Yuta | `POST /api/ai/yuta` |

## 4. Background workers

- `PaymentVerificationReminderWorker` — IBFT unverified past 24h → email + in-app notify
- `UnreadMessageEscalationWorker` — unread > 1h → email + in-app notify

## 5. Frontend nav

- `/messages` Inbox  
- `/orders` Orders  
- `/marketplace` Inventory  
- Yuta FAB on dashboard layout  
