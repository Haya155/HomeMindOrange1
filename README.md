# HOMEmind

## Smart Home Maintenance Platform

HOMEmind is a full-stack web platform that connects homeowners, household equipment, AI-assisted troubleshooting, technicians, authorized service centers, companies, and administrators in one maintenance workflow.

## The problem

Home maintenance information is scattered across receipts, warranty papers, device details, technician contacts, and chat messages. This makes it difficult to remember equipment, identify providers, explain faults, follow repairs, and manage company equipment across locations.

## The solution

HOMEmind creates a single digital home-maintenance record. Customers can register equipment, review warranties, use AI for safe preliminary troubleshooting, submit service requests, follow provider activity, approve estimates, track invoices and payments, and leave ratings. The AI supports—not replaces—professional inspection. In an Individual Cycle, the customer reviews and edits the AI diagnostic summary before sending the request; the technician receives the approved technical description rather than the private transcript.

## Users and roles

| Role | Main responsibilities |
| --- | --- |
| Individual | Manage devices, warranties, requests, invoices, payments, and reviews |
| Technician | Receive jobs, submit estimates, complete services, and manage history |
| Service Center | Handle authorized repairs, staff, warranty requests, and operations |
| Company Admin | Manage company equipment, locations, and maintenance requests |
| Admin | Oversee users, providers, subscriptions, requests, payments, and reports |

## Core features

- Device records with manufacturer, category, warranty, and maintenance history.
- Role-based authentication and ownership-aware access with ASP.NET Core Identity.
- Individual and company maintenance request workflows.
- Technician and service-center workspaces.
- Estimates, invoices, payment tracking, receipts, and ratings.
- Arabic and English AI troubleshooting conversations.
- AI Diagnostic Summaries for a clear technician handoff.
- Subscription plans and AI usage limits.
- Email notifications, Google Maps directions, and reporting components.
- Responsive Light Mode and Dark Mode layouts.

## AI implementation

The project uses the existing `OllamaService` with a local `gemma3:4b` model through Ollama's `/api/chat` endpoint. It supports Arabic and English conversations, progressive diagnostic questions, safe first checks, and technical summaries containing the device, symptoms, conditions, confirmed checks, possible unconfirmed causes, and technician verification points. AI advice is preliminary and is not a guaranteed diagnosis.

## Business model

### Value proposition

One trusted home-maintenance memory for customers, structured requests for providers, and visibility across equipment and locations for companies.

### Business Model Canvas

| Block | HOMEmind model |
| --- | --- |
| Customer segments | Homeowners, independent technicians, service centers, brand agents, and companies |
| Value propositions | Equipment memory, warranty tracking, safe AI guidance, structured handoff, provider coordination, and service visibility |
| Channels | Web platform, role workspaces, onboarding, provider partnerships, and company accounts |
| Customer relationships | Self-service dashboards, AI assistance, notifications, service tracking, and reviews |
| Key activities | Platform development, device/request management, provider matching, AI assistance, subscriptions, and service coordination |
| Key resources | MVC application, SQL Server, Identity, Ollama service, provider network, and maintenance records |
| Key partners | Technicians, service centers, brand agents, equipment companies, Ollama, SMTP, maps, and payment providers |
| Revenue streams | Technician subscriptions, service-center and company plans, AI premium plans, premium features, and service referrals where applicable |
| Cost structure | Hosting, database/storage, AI compute, email/maps, payment integration, maintenance, and support |

Initial seeded examples documented in `DatabaseInitializer.cs` are: independent technician 30 JOD/month, service center/agent 40 JOD/month, company 50 JOD/month, AI Free 0 JOD with 5 messages/day, and AI Premium 5 JOD/month with a 2-day trial and 50 messages/day. Repair payments are separate from platform subscription revenue.

## Technology stack

- **Backend:** C#, ASP.NET Core MVC, .NET 10
- **Frontend:** Razor Views, HTML, CSS, JavaScript, Bootstrap, Bootstrap Icons
- **Database:** SQL Server and Entity Framework Core 10.0.14
- **Authentication:** ASP.NET Core Identity and role authorization
- **AI:** Ollama HTTP service with `gemma3:4b`
- **Email:** MailKit 5.0.0 and SMTP
- **Reporting:** ClosedXML 0.105.1 and QuestPDF 2026.9.2

## Architecture and workflow

HOMEmind follows MVC: Razor Views provide the UI, area Controllers enforce role workflows, Services encapsulate AI/email/notifications/payments, and EF Core persists identity, equipment, service, subscription, AI, and payment data. The workflow is: register and verify, add a device, describe the fault, review the AI summary when applicable, submit the request, provider processes it, estimate is approved if needed, service is completed, payment outcome is recorded, and the customer leaves a review.

Important entity groups include `AIConversation`, `AIMessage`, `AIUsageLog`, `ServiceRequest`, `ServiceEstimateItem`, `ServiceInvoiceItem`, `SubscriptionPayment`, `SubscriptionTransaction`, `Company`, `CompanyLocation`, `Technician`, and `ServiceCenter`.

## Integrations

- **Ollama:** Local AI chat and summary generation.
- **JoPACC:** Payment initiation and confirmation; live settlement depends on gateway availability and credentials.
- **SMTP/MailKit:** Account and workflow notifications.
- **Google Maps:** Service coordinates, addresses, and directions.

## Local development setup

Prerequisites: .NET 10 SDK, SQL Server, a compatible IDE, and Ollama with the configured model.

1. Open `HomeMindOrange1.csproj`.
2. Configure existing local settings securely with user secrets or environment variables.
3. Start SQL Server and Ollama with `gemma3:4b` available.
4. Run `dotnet restore`.
5. Run using the existing development profile or `dotnet run`.
6. Open the HTTPS URL printed by the application, commonly `https://localhost:7200`.

The startup initializer applies migrations and seeds roles/plans according to the existing configuration. Do not commit credentials, use production data, or execute real payments during testing.

## Testing status and limitations

The full documentation distinguishes source implementation from verified runtime behavior. Historical reported issues include invoice visibility, notification routing, map selection, photo persistence, modal behavior, and payment gateway errors. Full role regression, AI feature testing, and live payment settlement must be rerun against the final local environment before claiming production readiness.

## Project materials

- [Full project documentation](docs/HOMEmind_Documentation.docx)
- [Final four-slide presentation](docs/HOMEmind_Exact_4_Slides.pptx)
- [Figma mockup and wireframe](https://www.figma.com/design/Y5JTY3OI3hNdjhnKm58JSs/Mockup-Wirefame?node-id=0-1&t=SK247HOeaD9OgqBdD-1)
- [GitHub repository](https://github.com/Haya155/HomeMindOrange1)

## Project information

- **Project:** HOMEmind — Smart Home Maintenance Platform
- **Developer:** Haya Ahmad
- **Program:** Orange Coding Academy, Full-Stack Web Development
- **Repository:** `Haya155/HomeMindOrange1`

## Future improvements

- Complete payment reconciliation and settlement testing.
- Add automated integration and authorization regression tests.
- Resolve and verify remaining UI and workflow issues.
- Expand AI validation, monitoring, and image-assisted diagnostics.
- Prepare production deployment and monitoring.
- Consider a native mobile application in a later phase.
