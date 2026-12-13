# Yuta — DB-grounded ChatGPT-style assistant

## What it is

Yuta is Upstart’s in-app AI assistant. It **always queries SQL Server first**, then optionally asks OpenRouter to phrase a natural ChatGPT-like reply **only from those rows**. It does not use a vector knowledge index.

## UI

Unchanged: floating AI drawer → `POST /api/ai/yuta` with `{ message, history }`.

## Turn loop

1. Authenticate (JWT). Role from `IRoleService` only.
2. Intent gate — refuse CNIC/passwords/OTP/IBAN/cards, mutations, jailbreaks, out-of-scope chat.
3. Database query — orders, mentor bookings, or recommend mentors/vendors/marketing/couriers (niche + optional budget).
4. If facts exist and OpenRouter is configured → grounded LLM reply.
5. If the LLM returns a capability menu / ignores facts → fall back to the deterministic DB text (`degraded: true`).

## Example questions

| Question | Source |
|----------|--------|
| How many of my orders are pending? | `ORDER_MASTER` for the signed-in user |
| Do I have any active sessions? | `PLATFORM_MENTOR_BOOKINGS` |
| Recommend mentors for a saffron business | Mentor profiles / masters |
| Recommend suppliers for … | Vendor profiles / masters |
| Marketing within 5000 budget | Service offerings / marketing master prices |
| Courier under budget / for my area | Courier master + offerings |

## Refuse

CNIC, passwords, OTP, IBAN, cards, “delete/approve for me”, cricket/cooking/world knowledge outside Upstart.

## Config

```json
"OpenRouter": {
  "ApiKey": "",
  "Model": "openai/gpt-4o-mini",
  "BaseUrl": "https://openrouter.ai/api/v1",
  "MaxTokens": 400
}
```

Prefer `$env:OPENROUTER_API_KEY`. Without a key, Yuta still answers from the database (deterministic text, `degraded: true`).

## Key files

| Path | Role |
|------|------|
| `Services/Platform/YutaAiService.cs` | Orchestrator + fluff filter |
| `Services/Platform/Yuta/YutaIntentGate.cs` | Intent + niche/budget parse |
| `Services/Platform/Yuta/YutaDbQueryService.cs` | Live SQL answers |
| `Services/Platform/Yuta/YutaPromptBuilder.cs` | ChatGPT-style grounded prompt |
| `Services/Platform/Yuta/YutaOpenRouterClient.cs` | Chat completions only |
| `Controllers/Platform/YutaController.cs` | API |

## Tests

```powershell
dotnet test Upstart.Tests\Upstart.Tests.csproj --filter "FullyQualifiedName~Yuta"
```
