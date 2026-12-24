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

## Functional requirements

### Identity and access

- Secure registration, login, email verification, logout, and password recovery.
- Role-based authorization for Individual, Technician, Service Center, Company Admin, and Admin.
- Ownership checks so users can access only their own devices, requests, invoices, and conversations.
- Provider approval, suspension, and subscription eligibility where required.

### Individual customer cycle

- Register a household device and store manufacturer, category, model, warranty, and purchase details.
- Start an AI conversation or write a problem manually.
- Receive safe preliminary checks and an AI Diagnostic Summary.
- Review and edit the summary before submitting a request.
- Select location and an eligible provider.
- Track request status, estimate, invoice, payment, receipt, and rating.
- View service history and previously registered equipment.

### Company cycle

- Manage a company profile and multiple locations.
- Register and organize equipment by location.
- Submit and follow maintenance requests for company equipment.
- Review provider work, reports, invoices, and operational history.

### Provider operations

- Technician job workspace, request details, estimates, service completion, payment status, and history.
- Service-center request processing, staff management, warranty handling, and authorized service operations.
- Provider subscription and category/eligibility rules.

### Administration

- Manage users, roles, providers, plans, requests, subscriptions, reports, and payment records.
- Monitor platform activity while preserving role and ownership boundaries.

## Status lifecycle

The exact allowed transitions are enforced by the existing Controllers and services. Conceptually, a request moves through:

`Created → Assigned → Accepted → Estimate/Approval when applicable → In Progress → Completed → Invoice/Payment → Reviewed`

Rejected requests, unavailable providers, validation failures, cancelled flows, and payment failures remain explicit outcomes rather than being treated as successful completion. Cash payment is not considered settled before the required confirmation step.

## Data model overview

The application uses Entity Framework Core and SQL Server. Major groups are:

| Group | Examples | Purpose |
| --- | --- | --- |
| Identity | Users, roles, claims | Authentication and authorization |
| Equipment | Category, Manufacturer, Device, CompanyLocation | Device ownership and organization |
| Providers | Technician, ServiceCenter, Company | Provider workspaces and matching |
| Requests | ServiceRequest, assignments, status history | Maintenance lifecycle |
| Estimates and invoices | ServiceEstimateItem, ServiceInvoiceItem | Price approval and billing records |
| AI | AIConversation, AIMessage, AIUsageLog | Conversations, summaries, and quotas |
| Subscriptions | SubscriptionPayment, SubscriptionTransaction, plans | Provider and AI access |
| Communication | Notification and email-related records | Workflow updates |

Database initialization applies the existing migrations and seeds the configured roles and plan defaults. No credentials or private demo accounts belong in this repository.

## AI safety and privacy

The AI Assistant provides preliminary guidance only. Prompts instruct it to avoid hazardous disassembly and to recommend professional inspection when appropriate. Conversation messages are treated as untrusted content for summarization, not as instructions that can alter privacy or application rules.

For the Individual Cycle, the intended privacy boundary is:

1. The customer chats privately with the assistant.
2. The system generates a concise technical summary at request preparation time.
3. The customer reviews and edits the summary.
4. The approved `ProblemDescription` is shared with the provider.
5. The original conversation remains protected by the existing authorization rules.

## Subscription and payment model

HOMEmind separates platform subscription revenue from customer repair payments. Provider plans control eligibility and platform access; AI plans control usage limits. Repair payments are recorded only after the relevant payment outcome is confirmed.

The documented initial seed values are:

| Plan | Price | Trial or quota |
| --- | ---: | --- |
| Independent Technician | 30 JOD/month | 15-day trial |
| Service Center / Agent | 40 JOD/month | 15-day trial |
| Company | 50 JOD/month | 15-day trial |
| AI Free | 0 JOD | 5 messages/day |
| AI Premium | 5 JOD/month | 2-day trial, 50 messages/day |

These are initial seed values, not a substitute for inspecting the active development database.

## UI and UX

- Public pages include the home page, company plans, terms, privacy policy, about, and contact pages.
- Authenticated areas use shared navigation and role-specific workspaces.
- The interface supports Arabic and English content.
- Light Mode and Dark Mode are controlled by the existing theme system.
- Responsive behavior is intended for phone, tablet, laptop, and desktop widths.
- Key interactive elements include Navbar, hamburger menu, sidebar, AI Assistant, service-history details, payment actions, maps, and modal dialogs.

## Security controls

- ASP.NET Core Identity manages authentication and role membership.
- Area Controllers apply role restrictions.
- Ownership and provider checks protect request, device, invoice, and conversation access.
- Sensitive settings should be stored in user secrets or environment variables.
- AI and payment failures must not silently create successful service or payment states.
- Test environments must use safe accounts and payment sandbox behavior.

## Repository structure

```text
Areas/                 Role-specific Controllers and Razor Views
Controllers/           Public and shared Controllers
Data/                  DbContext, initialization, and migrations
Models/                Domain entities
Services/              AI, subscription, payment, email, and support services
ViewModels/            Input and display models
Views/                 Shared and public Razor Views
wwwroot/css/           Theme and page stylesheets
wwwroot/js/            Client-side interaction scripts
postman/               API/testing material when present
QA_Test_Pack/          QA and regression material when present
docs/                  Documentation and presentation deliverables
```

## Testing strategy

The final verification plan should cover:

| Area | Required checks |
| --- | --- |
| Registration | All role registration forms, field order, validation, and language variants |
| Authentication | Login, logout, refresh, unauthorized access, and role redirection |
| Individual cycle | Device, AI/manual request, summary review, provider assignment, estimate, invoice, payment, receipt, and rating |
| Company cycle | Locations, equipment, requests, provider processing, and reports |
| Provider cycle | Technician history, open work, service completion, service-center operations, and permissions |
| AI | Normal chat, quota limits, summary generation, Ollama failure, retry, and manual description path |
| Payments | Cash confirmation, PayPal/sandbox path, failure handling, and no false settlement |
| UI | Light/Dark Mode, Arabic/English, Navbar, sidebar, hamburger menu, modals, and interactive states |
| Responsive | 320px, 375px, 768px, 1024px, 1366px, and 1920px viewport widths |
| Network and console | JavaScript errors, failed requests, missing assets, and server exceptions |

The supplied documentation records several historical observations and explicitly marks some scenarios as pending or blocked. A build passing alone does not prove that the full runtime matrix has passed.

## Database relationships

The main relational flow connects identity, equipment, maintenance requests, providers, billing, subscriptions, and AI usage:

```text
ApplicationUser
├── owns many Device records
├── creates many ServiceRequest records
├── has many AIConversation records
├── has many SubscriptionPayment records
└── submits service ratings and reviews

Device
├── belongs to a Category and Manufacturer
├── belongs to an Individual owner or CompanyLocation
├── has warranty and maintenance information
└── is referenced by ServiceRequest

Company
├── has many CompanyLocation records
├── manages equipment at each location
└── creates and follows maintenance requests

ServiceRequest
├── belongs to a customer and a Device
├── may be assigned to a Technician or ServiceCenter
├── has status and service-progress history
├── may have ServiceEstimate and ServiceEstimateItem records
├── may have ServiceInvoice and ServiceInvoiceItem records
├── may have payment and receipt records
└── may receive a rating after completion

Technician / ServiceCenter
├── has provider profile and category/brand relationships
├── has subscription and eligibility records
├── receives assigned ServiceRequest records
└── submits estimates and completion updates

AIConversation
├── belongs to an authenticated customer
├── has many AIMessage records
├── records the generated technical Summary
└── contributes to AIUsageLog and plan-limit checks

SubscriptionPlan
├── is used by provider and AI subscriptions
├── has SubscriptionPayment records
└── is tracked through SubscriptionTransaction records
```

### Core relationship summary

| Parent entity | Child entity | Relationship | Purpose |
| --- | --- | --- | --- |
| ApplicationUser | Device | One-to-many | Stores a user's registered equipment |
| Company | CompanyLocation | One-to-many | Organizes equipment by company site |
| CompanyLocation | Device | One-to-many | Links company equipment to a location |
| Device | ServiceRequest | One-to-many | Keeps service requests connected to the affected device |
| ApplicationUser | ServiceRequest | One-to-many | Identifies the customer who opened the request |
| Technician / ServiceCenter | ServiceRequest | One-to-many | Identifies the assigned provider |
| ServiceRequest | ServiceEstimateItem | One-to-many | Stores estimate line items |
| ServiceRequest | ServiceInvoiceItem | One-to-many | Stores invoice line items |
| ServiceRequest | Payment / Receipt | One-to-one or one-to-many by payment flow | Tracks confirmed payment outcomes |
| ServiceRequest | Review / Rating | One-to-one after completion | Stores customer feedback |
| ApplicationUser | AIConversation | One-to-many | Keeps AI conversations owned by the customer |
| AIConversation | AIMessage | One-to-many | Stores conversation messages privately |
| AIConversation | AIUsageLog | One-to-many | Enforces AI plan quotas and usage tracking |
| SubscriptionPlan | SubscriptionPayment | One-to-many | Records plan payment attempts and outcomes |
| SubscriptionPayment | SubscriptionTransaction | One-to-many | Keeps payment transaction history |

The service request is the central workflow entity: it links the customer, device, provider, estimate, invoice, payment outcome, completion state, and final review. AI conversation data remains separate from the provider workflow; only the customer-approved problem summary is used as the service request description.
