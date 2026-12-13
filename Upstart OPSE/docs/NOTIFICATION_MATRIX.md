# Upstart notification matrix (email + in-app)

| Event | In-app type | Email | Recipients |
| --- | --- | --- | --- |
| Signup OTP | — | Signup OTP | Applicant |
| Welcome / username | Profile | Welcome / username | New user |
| Password reset OTP / temp password | — | Reset / temp password | User |
| Profile submitted / verified / rejected | Profile | Verified / reverted | Provider |
| Connection request | Connection | Connection request | Target |
| Connection accepted | Connection | Connection accepted | Requester |
| Inquiry created (contact / quote) | Inquiry | Inquiry | `ToUserIds` + admins (or support email) |
| Inquiry reply | Inquiry | Inquiry reply | Original sender (or guest email) |
| Mentor booking created (free or paid hold) | Booking | Booking status | Entrepreneur + mentor |
| Mentor booking confirmed (payment verified / Stripe) | Booking | Booking status Confirmed | Entrepreneur + mentor |
| Order created / cancelled / Stripe paid | Order | Platform notification email | Buyer, provider, admins |
| IBFT proof uploaded | Payment | New order payment proof | Provider |
| Payment verified / rejected | Payment / Order | Payment status | Buyer |
| Payment verification overdue (24h / 48h) | Payment | Reminder / escalation | Provider / admin |
| Unread message / support escalate | Message | (messaging path) | Recipient |
| Low stock | — | Low stock alert | Vendor |
| Product approve / reject | — | Item approval email | Vendor (when wired) |
| Service offering archived | — | — | Owner (in-app optional) |

## Ranking note (search)

Search ranking is rule-based: match-reason count → average rating → review count. Courier compare uses a separate scoring path (coverage + rate + ETA).

## Verification note (FYP report)

High-trust “agencies” map to the **Marketing** role in this codebase. Admin approval flows in Verification Approvals apply to Vendor, Mentor, Marketing, and Courier.
