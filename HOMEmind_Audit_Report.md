# HOMEmind Full Application Workflow & Integration Audit

**Audit date:** 2026-12-15 (Asia/Amman)  
**Scope:** Code inspection plus safe, non-destructive checks against the currently running local instance.  
**Audit status:** Incomplete for authenticated end-to-end workflows because isolated credentials, database test authority, and working protected-route browser access were not available.

## Executive summary

The application is a single ASP.NET Core MVC application targeting .NET 10. The source contains substantial role-based workflows and ownership checks, but this audit cannot certify the system end to end. The public landing page was observed successfully. A normal `dotnet build --no-restore` reached compilation but failed only when copying the executable because the running `HomeMindOrange1.exe` was locked. The in-app browser then failed while navigating protected routes with `ERR_HTTP_RESPONSE_CODE_FAILURE`; no authenticated workflow was therefore claimed as passed.

Highest-priority items are: reproduce and resolve the protected-route/runtime failure; provide an isolated test database and test accounts; configure PayPal Sandbox and Ollama for integration testing; and add automated integration tests.

## 1. Feature and architecture inventory

Observed inventory from the project:

- 65 controller files, 32 domain/model files, 11 service files, 224 Razor views, and 16 migration files.
- ASP.NET Core MVC with Areas and conventional routing; areas include Admin, Company, Individual, Management, ServiceCenter, and Technician.
- ASP.NET Core Identity with roles: `Individual`, `Technician`, `ServiceCenter`, `CompanyAdmin`, and `Admin`.
- SQL Server via Entity Framework Core and `ApplicationDbContext`; startup applies migrations and seeds roles/plans.
- Core entities: users, devices, companies/locations, service centers/brands, technicians/categories, service requests/status history, estimates/items, invoices/items, payments, reviews, warranty claims/alerts, notifications, provider plans/subscriptions/payments, AI conversations/messages/plans/subscriptions/usage logs, and subscription transactions.
- External/background integrations: PayPal Orders v2 client, local Ollama AI at `http://localhost:11434`, and a 24-hour warranty-monitoring hosted worker.
- Forms and POST actions use antiforgery in the inspected device, live-dispatch, and subscription flows; all role controllers inspected have role authorization at controller level.

### Role workflow map

| Role | Discovered responsibilities |
|---|---|
| Individual | Registration/login, profile, devices, device details/history, AI assistant, service dispatch, request history, estimates, invoices/payments, notifications, technician ratings, warranty/repair-replace management. |
| Technician | Approval/pending state, profile, requests, active services, history, estimates, completion/reporting, earnings, notifications, provider subscription, provider AI. |
| ServiceCenter | Approval/pending state, requests, completion/history, staff, profile, notifications, provider subscription. Warranty requests are brand-related. |
| CompanyAdmin | Company profile, equipment/locations, maintenance, live dispatch, requests, technicians, estimates/invoices, reports, warranty, AI assistant, subscription. |
| Admin | Dashboard, users, agents, technicians, companies, categories, requests, payments, subscriptions, reports, profile. |

## 2. Tests executed and results

### Build and test setup

| Check | Result | Evidence/limitation |
|---|---|---|
| `dotnet build --no-restore` | BLOCKED/ENVIRONMENT | Compilation proceeded; final copy failed because the already-running `bin\\Debug\\net10.0\\HomeMindOrange1.exe` was locked by process 19904. |
| Existing automated test project discovery | NOT TESTED | No test project was found by the project-file scan; only the application solution/project was present. |
| Destructive database/data tests | NOT TESTED | Deliberately not run without an isolated database and explicit test-data authority. |
| Browser public landing page | PASS | Running local HTTPS instance loaded `https://localhost:7200/`; title and landing content were visible, including registration and service links. |
| Browser protected routes | BLOCKED/FAILED OBSERVATION | Navigation to `/admin/dashboard` produced `ERR_HTTP_RESPONSE_CODE_FAILURE`; subsequent route checks were affected by the browser error document. This is not interpreted as a valid authorization result. |

### Authentication and authorization

**Code inspection:** role attributes are present on the inspected Area controllers. Management controllers allow `Individual,CompanyAdmin`; provider AI allows `Technician,ServiceCenter`; subscription checkout allows the four non-admin customer/provider roles. Cookie configuration sets `/login` and a 14-day sliding session. Identity confirmation is disabled.

**Executed:** public landing page only.  
**Not executed:** registration POST, duplicate registration, invalid password, login/logout, role assignment, approval flow, access-denied behavior, direct cross-role URL access, session expiry, and post-login redirects. These require authenticated isolated accounts and a functioning protected route.

### Business workflows

No business workflow is marked passed because no test account was created or used and no data-changing form was submitted. The code maps the main intended flows as follows:

- Individual device ownership is filtered by `UserId`; edit/delete uses an ownership query; uploads validate extension and file signatures.
- Live dispatch validates the selected device belongs to the user, validates provider eligibility, prevents concurrent active requests for a device with a serializable transaction, writes a request/status-history row, and creates a provider notification.
- Technician/service-center paths update service status, estimates, completion, reports, and notifications through their role controllers and services; runtime behavior remains unverified.
- Company equipment and request paths are present and use company-scoped base/controller queries; runtime isolation remains unverified.
- Admin management pages and mutations exist and require the Admin role; runtime effects remain unverified.

### Database and data flow

**Code-inspected safeguards:** composite keys for technician/category and service-center/brand; unique user/company and user/service-center relationships; check constraints for device ownership, request statuses, warranty status, technician type, review ratings, and subscription owner; decimal precision for financial values; no-cascade behavior for HOMEmind entities.

**Runtime verification:** BLOCKED. No safe isolated insert/update/delete verification was performed. Foreign-key behavior, migration application against the configured SQL Server, duplicate prevention under load, and record ownership were not independently observed.

### PayPal and subscriptions

PayPal is configured for Sandbox (`https://api-m.sandbox.paypal.com`) and converts JOD to USD. The implementation creates Orders v2 orders with idempotency headers, captures on return, verifies completion, custom ID, USD currency, and amount, and activates the subscription only after verification inside a serializable transaction. It also handles cancellation and duplicate completion states.

**Result: BLOCKED.** `PayPal:ClientId` and `PayPal:Secret` are empty in `appsettings.json`; no Sandbox account/credentials were available and no payment was attempted. Failed, canceled, pending, renewal, expiry, duplicate-payment, and ownership behavior therefore remain untested.

### AI and notifications

Ollama calls target local `gemma3:4b`; AI subscription logic has daily usage accounting, premium-feature gating, serialized usage reservation, and refund support. Notifications are persisted with recipient, read state, message, and target URL. Warranty monitoring runs once at startup and every 24 hours.

**Result: BLOCKED/NOT TESTED.** Ollama availability, AI error handling, context isolation, quotas, notification recipient/link/read-state behavior, and warranty worker output were not exercised. No email provider was discovered in the inspected service/configuration inventory.

### UI, forms, and errors

The landing page rendered and exposed expected navigation links. No authenticated forms were submitted. Browser console logs and server exception logs for protected pages could not be reliably collected after the browser route failure. Required-field, invalid-input, empty-state, search/filter, loading, NotFound, and AJAX/fetch behavior remain not tested.

## 3. Findings and bugs

### F-001 — Protected-route check used an incorrect URL (Audit correction)

- **Expected:** Unauthenticated access to a protected route should redirect to `/login` or return a controlled access-denied response.
- **Observed:** The earlier browser attempt used `/admin/dashboard`, but `Areas/Admin/Controllers/DashboardController.cs` maps the action explicitly to `/admin-dashboard`. The earlier `ERR_HTTP_RESPONSE_CODE_FAILURE` therefore does not prove an authorization or application failure. CLI HTTPS checks were separately blocked by the local Schannel certificate environment.
- **Correct reproduction target:** `https://localhost:7200/admin-dashboard` without relying on existing credentials.
- **Current status:** NOT CONCLUSIVE; re-test the correct route in the real browser after confirming the local certificate/runtime path.
- **Files/areas:** `Areas/Admin/Controllers/DashboardController.cs`, `Program.cs`, and local HTTPS/runtime configuration.

### F-002 — PayPal Sandbox activation cannot yet be proven (High for payment release)

- **Expected:** Sandbox payment creation/capture can be exercised with non-production credentials.
- **Observed:** `appsettings.json` contains empty PayPal client ID/secret, but a User Secrets file exists and is protected from this audit process. No PayPal environment-variable names were present. Therefore the effective runtime values cannot be safely confirmed from the current shell.
- **Reproduction:** Open `appsettings.json`; then run the app in its configured Development profile and verify the checkout page’s configured/not-configured state without exposing secret values.
- **Likely cause:** either credentials are supplied through inaccessible User Secrets, or they are absent.
- **Files:** `appsettings.json`, `Services/PayPalService.cs`, `Controllers/SubscriptionCheckoutController.cs`.

### F-003 — Automated regression coverage absent (High)

- **Expected:** authentication, authorization, ownership, status transitions, payment verification, and integrations should have repeatable tests.
- **Observed:** no test project was discovered in the repository scan.
- **Impact:** the audit cannot automatically protect the many role/data-flow branches.

## 4. Coverage matrix

| Phase | Passed | Failed | Blocked | Not tested |
|---|---:|---:|---:|---:|
| Discovery/code inventory | 1 | 0 | 0 | 0 |
| Authentication/authorization | 0 | 0 | 1 | 8+ |
| Business workflows | 0 | 0 | 1 | All data-changing role workflows |
| Database/data flow | 0 | 0 | 1 | All runtime persistence assertions |
| PayPal/subscriptions | 0 | 0 | 1 | All external payment scenarios |
| AI/notifications | 0 | 0 | 1 | All runtime integration scenarios |
| UI/forms/errors | 1 limited | 0 | 1 | Most authenticated/form scenarios |
| Automated tests | 0 | 0 | 1 | Full suite |

## 5. Recommended priority

1. **Critical:** reproduce and resolve the protected-route runtime failure with server logs and a clean local launch; re-run unauthenticated and cross-role access tests.
2. **High:** provision an isolated SQL Server test database and isolated accounts for all five roles; execute ownership and status-transition workflows.
3. **High:** configure PayPal Sandbox through user-secrets/environment variables and test verified capture, amount/currency mismatch, cancellation, duplicate return, and expiry.
4. **High:** add an ASP.NET Core integration-test project using `WebApplicationFactory`, isolated database fixtures, antiforgery-aware clients, and role/account fixtures.
5. **Medium:** add Ollama-available/unavailable tests and notification/warranty-worker assertions.
6. **Medium:** add browser smoke tests for public routes, login, each role dashboard, forms, validation, console errors, and broken links.
7. **Low:** add concurrency and pagination/search regression coverage where those features are present.

## 6. Audit integrity notes

- No application source file or existing application data was intentionally modified or deleted by this audit.
- The working tree was already dirty before the report was written; existing modifications and untracked files were preserved and not interpreted as audit changes.
- No passwords, tokens, API keys, or secret values are included in this report.
- This report distinguishes code inspection from executed tests and does not claim unexecuted workflows passed.

