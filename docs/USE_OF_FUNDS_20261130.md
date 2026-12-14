# Public Use of Funds — November 30, 2026

The public campaign tab now has three compact figures: Amount Raised, Published
Expenses, and Reported Balance. Financial details expands the existing refunds,
fees, transfer totals, calculation description, and report date.

Expenses and outcomes share a vertical timeline, sorted newest first by date.
An expense shows its date, payment purpose, exact USD amount, and View receipt
only when an approved public receipt exists. A receipt opens in a separate tab;
the public endpoint returns the validated PDF/image without forcing a download.
Private originals and unapproved copies retain their existing access controls.

Outcomes show the published achievement, with photos/captions and a details
link when available. Sources are published ledger outcome entries and published
campaign Result updates; preparatory Progress updates remain in Updates.
Gallery photos are batch-loaded only for those published results. No photos,
outcomes, or spending are fabricated. An empty timeline shows exactly
“No published activity yet”. The timeline remains one column on mobile; summary
figures become compact rows and photos stack within their outcome.

The API enforces campaign and currency scope, reconciled/published ledger status,
publication dates, and result publication before serialization. Transfers remain
in the financial breakdown. Internal ledger behavior is retained. Existing VND
history keeps its recorded currency. No database migration or development data
edit was needed. The server-rendered public report uses the same filtered data,
receipt labels, outcome photos, details links, and empty-state text.

Verification artifacts are in `artifacts/use-of-funds-20261130`:

- Frontend tests cover compact figures, sorting, photos/captions, receipt/details
  links, unavailable receipts, campaign-only requests, and the empty state.
- SQL Server integration covers own/other campaign and platform ledgers,
  draft/reconciled/unpublished/future entries, USD/VND separation, public result
  photos, private receipt copies, future receipt access, and server-rendered HTML.
- Existing receipt tests verify PDF content, absence of a forced attachment,
  and the nosniff header. The original private-document checks still run.
- SQL Server regression: 179/179 pass with no skips. Frontend: 265/265 pass.
  Backend solution build and frontend production build pass; ESLint passes.
  The existing main-bundle size advisory remains.
- Browser access host was unavailable. Native computer use then stopped because
  it could not verify the current browser URL for policy enforcement. No further
  UI automation was attempted. Desktop/mobile visual inspection is unverified.

The updated app remains at http://localhost:5173 with API port 5080. No real email
was sent, no payments were initiated, and no production deployment was performed.
