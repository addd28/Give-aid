# Give-AID en-US and USD standardization — November 30, 2026

Public, member, and admin interfaces use American English. Document language,
API Content-Language, date formatting, PayPal SDK locale, editor controls,
validation, email templates, receipts, and reports follow that choice. Names,
messages, articles, and independent CMS edits retain their submitted language.

Donation labels include Donate to Give-AID, Donate to This Campaign, Donation
Amount, Amount Raised, Fundraising Goal, Use of Funds, and Volunteer Applications.
The form shows the approved payment recipient before continuing; the checkout
summary shows the amount with USD and the saved recipient.

`frontend/src/shared/money.ts` formats exact integer cents as `$1,250.00`.
Campaigns, donations, expenses, account history, dashboard, and reports share it.
`Infrastructure/MoneyDisplay.cs` provides the equivalent server formatting for
receipts and public HTML. Historical amounts display their recorded currency.
CSV financial values remain exact decimal strings with a separate currency
column, so spreadsheets can read the numeric amount without parsing currency
symbols. No exchange-rate estimate is included in campaign API responses.

The API validates positive decimal(18,2) amounts. The client normalizes `25.5`
to the string `25.50` without floating point arithmetic. The real PayPal adapter
sends `currency_code: "USD"` and two-decimal strings. Completion requires a
server-read completed order and final COMPLETED capture with the expected amount,
currency, merchant, invoice, and donation references. Browser approval alone
cannot mark a donation Paid. Lost capture responses reconcile the same order.

Article editor controls are English, including headings, bold/italic, lists,
links, upload, alternative text, captions, and preview. SQL integration checks
save formatted HTML and an uploaded image, then retrieve the published article
with its heading, bold text, list, image URL, and caption intact. Draft image
ownership and publication access controls remain in force.

## Reviewed demo data

`data/en-us-usd-review.json` contains the approved before/after values.
`scripts/Standardize-EnUsUsd.ps1` previews by default; `-Apply` takes a COPY_ONLY
CHECKSUM backup and verifies it before a serializable update. It updates only
allowed system fields whose current values match a reviewed snapshot, and
rolls back if the complete Donations/PaymentTransactions SHA256 hashes change.

Thirty system records were updated, with one final US spelling correction.
One independently edited field, Programmes/3/Description, was skipped. Existing
Sandbox campaign 16 and independently created campaign 17 were excluded from
the manifest. USD goals are deliberate seed values, not converted VND totals.
All historical donation/payment columns, including recorded amount and currency,
were unchanged. Reports and backup paths are under
`artifacts/en-us-usd-20261130/data-applied-*.json`.

## Verification and live Sandbox boundary

Frontend: 263/263 tests pass, production build passes, ESLint passes. The build
retains a bundle-size advisory for the main chunk. The backend solution builds
with zero warnings/errors. SQL Server regression: 178/178 pass, no skips, recorded in
`artifacts/en-us-usd-20261130/backend-tests.log`.

Tests cover both Give-AID and campaign destinations through order, capture,
confirmation, composed receipt, and admin report, using distinct test merchants
and a deterministic PayPal adapter. A separate test invokes the real HTTP
adapter with a recording handler to verify USD/two-decimal JSON serialization.
Other tests cover invalid API amounts, wrong currency, mismatched captures,
replay/concurrency, historical VND exclusion, article persistence, and SMTP
loopback. These are automated integration checks, not PayPal-hosted captures.

The existing Organization Sandbox account is configured. At the last presence
check, GiveAid Client ID, Client Secret, and Merchant ID were still absent; the
user is completing that separate account. A published Give-AID donation-purpose
page is also absent. No new live Give-AID capture has been claimed or fabricated.
The existing campaign Sandbox payment is historical evidence, not a new test.
The browser automation host was unavailable, so desktop/mobile visual approval
and a new PayPal-hosted buyer approval/capture remain unverified.

After saving the separate GiveAid app locally:

1. Restart the API so it reads the new user-secrets. Keep Email:Enabled=false
   and InterviewEmail:BackgroundEnabled=false during payment verification.
2. Run `powershell -NoProfile -File .\scripts\Initialize-GiveAidSandboxDemo.ps1`.
   This local-only helper refuses a merchant already used by an organization,
   checks the Sandbox connection before approving the recipient, and creates
   an explicitly labeled Sandbox purpose only when no purpose exists. It never
   overwrites an existing purpose draft or reassigns an existing recipient.
3. Open `/support-giveaid` and `/donate/new?programme=paypal-sandbox-usd-test`.
   Use separate test amounts, such as $25.50 and $10.25. Confirm each recipient
   before checkout and approve with a Sandbox buyer account.
4. Verify the matching USD amount in PayPal, server-confirmed Paid status,
   donation detail, composed receipt, and admin USD report. A live email delivery
   is not required; use the tested local SMTP catcher if email transport needs
   inspection. Record new order/capture evidence without credentials or tokens.

The application remains available at http://localhost:5173 (API port 5080).
No real email was sent and no production payment or deployment was performed.
