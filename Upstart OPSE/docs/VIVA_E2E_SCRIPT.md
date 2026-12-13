# Viva / demo end-to-end script

Run API + React dashboard. Apply SQL seeds if needed:

- `Scripts/03_Platform_Orders.sql` (inquiries tables)
- `Scripts/17_Seed_Courier_Compare_Demo.sql`
- `Scripts/18_Mentor_Weekly_Templates.sql`
- `Scripts/19_Seed_Marketing_Branding_Packages.sql`

## Flow

1. **Auth** — Login as Entrepreneur, Vendor, Mentor, Marketing, Courier, Admin (JWT roles).
2. **OTP** — Sign up a new user; verify email OTP; complete profile.
3. **Verification** — Admin → Verification Approvals → approve Vendor/Mentor/Marketing/Courier (Marketing = agencies).
4. **Search** — Find Vendors / Mentors / Marketing / Couriers; open a public profile.
5. **Bookmark** — Save a provider; open Favorites.
6. **Connect** — Entrepreneur sends connection + intro; provider accepts under Pending.
7. **Book mentor** — Mentor Center → Availability (optional custom slots) → Entrepreneur books slot → Session checkout.
8. **Pay** — Upload IBFT proof **or** Pay with Stripe → mentor/admin verifies → booking Confirmed emails.
9. **Order** — Marketplace cart → COD/IBFT/Stripe; admin/provider verifies IBFT proof.
10. **Inquiry** — Landing `/contact` guest form; Entrepreneur **Request quote** on profile; provider **Inquiry Inbox** reply.
11. **Courier compare** — Find Couriers → from/to/weight → ranked rates/ETA table; browse grid below.
12. **Admin offerings** — Admin → Service Offerings → Archive; owner can archive from Service Pricing.
13. **Yuta** — Open chat drawer; ask for vendors/mentors/counts (OpenRouter key required for LLM path).
14. **Mobile** — Resize to ~375px; hamburger opens overlay drawer.

## Smoke checklist

- [ ] Contact form shows success banner
- [ ] Quote appears in provider Inquiry Inbox
- [ ] Courier compare returns at least one row after seed
- [ ] Booking create emails (or SMTP log)
- [ ] Mobile menu opens/closes
- [ ] Archived offering disappears from public profile/search
