# HOMEmind

### AI-Powered Home Maintenance and Equipment Management Platform

HOMEmind is a full-stack web platform that connects individuals, independent technicians, authorized service centers, companies, and administrators in one digital maintenance ecosystem. It combines equipment management, warranty records, AI-assisted troubleshooting, service requests, estimates, invoices, payments, maintenance history, and ratings.

## 1. Problem

Individuals and companies often lose warranty information, equipment details, maintenance history, and provider contacts. They also lack clear visibility into request progress, service costs, and communication with technicians. Companies face the additional challenge of managing equipment across multiple locations.

## 2. Solution

HOMEmind provides a centralized equipment memory and maintenance workflow. Users can register equipment, manage warranties, consult an AI Assistant, create and track requests, connect with suitable providers, review estimates and invoices, track payment outcomes, and evaluate completed work. The platform supports professional decisions and does not replace qualified technicians.

## 3. Objectives

- Simplify equipment and maintenance management.
- Improve communication between customers and providers.
- Provide safe, accessible AI-assisted guidance.
- Create a centralized digital equipment memory.
- Improve transparency across maintenance workflows.
- Support preventive maintenance and informed decisions.
- Help companies manage equipment across locations.
- Provide dedicated workspaces for providers.
- Support a scalable subscription business model.

## 4. Users and role cycles

| Role | Responsibilities |
| --- | --- |
| Individual | Household equipment, warranties, AI consultation, requests, invoices, payments, history, and reviews |
| Technician | Profile, specialization, subscriptions, requests, estimates, service completion, payment status, and history |
| Service Center | Authorized operations, staff, brands/categories, warranty requests, estimates, invoices, and reports |
| Company Admin | Company profile, locations, equipment, maintenance requests, records, and reports |
| Admin | Users, roles, providers, eligibility, plans, requests, payments, and platform reports |

## 5. Individual Cycle

Register and verify → Add equipment → Describe the problem manually or consult AI → Review and edit the diagnostic summary → Select an eligible provider → Submit the request → Follow progress → Review estimate → Receive service → Review invoice and payment → Rate the service → View history.

## 6. Technician Cycle

Registration → Profile configuration → Provider eligibility → Receive request → Review problem → Accept or reject → Inspection and estimate → Maintenance → Completion → Payment tracking → Service history.

## 7. Service Center Cycle

Registration → Service-center configuration → Receive request → Review equipment and warranty → Process maintenance → Estimate and approval → Completion → Invoice and payment tracking.

## 8. Company Cycle

Company registration → Location management → Equipment registration → Maintenance request → Provider processing → Service tracking → Completion → Records and reports.

## 9. Admin Cycle

The Admin workspace manages users, roles, technicians, service centers, companies, provider approval, subscription plans, maintenance requests, payment records, and platform reporting.

## 10. AI Maintenance Assistant

The platform uses Ollama with the local `gemma3:4b` model through HTTP-based AI communication. The Assistant supports Arabic and English conversations, progressive questions, safe preliminary checks, image-assisted consultation, maintenance advice, and technical diagnostic summaries.

### AI workflow

1. Select equipment and describe the problem or provide an image.
2. The Assistant analyzes the available information and asks for relevant details.
3. It presents possible causes and safe checks without hazardous repair instructions.
4. It recommends professional inspection when appropriate.
5. It prepares a summary containing equipment, symptoms, conditions, image observations when available, confirmed checks, possible causes, and technician verification points.
6. The customer reviews and edits the summary before submitting the request.

The provider receives the approved technical description, not the customer's complete private conversation. AI guidance is preliminary and is not a guaranteed diagnosis.

## 11. Digital Equipment Memory

Each registered device can store its name, category, manufacturer, model, purchase details, warranty information, maintenance requests, service history, and related provider information.

## 12. Maintenance Request Lifecycle

`Request Creation → Provider Assignment → Acceptance → Inspection → Estimate and Approval when applicable → Maintenance in Progress → Completion → Invoice and Payment → Customer Review`

Rejections, cancellations, unavailable providers, and unsuccessful payments are separate outcomes. A payment is successful only after the required confirmation process.

## 13. Subscription and payment model

HOMEmind separates platform subscription payments from maintenance service payments.

| Plan | Monthly price | Trial or limit |
| --- | ---: | --- |
| Independent Technician | 30 JOD | 15-day trial |
| Service Center / Agent | 40 JOD | 15-day trial |
| Company | 50 JOD | 15-day trial |
| AI Free | Free | 5 messages/day |
| AI Premium | 5 JOD | 2-day trial, 50 messages/day |

These are documented initial plan values and may change according to the active database configuration.

## 14. Business Model Canvas

| Component | HOMEmind model |
| --- | --- |
| Customer segments | Individuals, homeowners, technicians, service centers, authorized agents, and companies |
| Value propositions | AI assistance, equipment memory, warranty management, organized services, and centralized visibility |
| Channels | Web platform, provider onboarding, digital marketing, and business partnerships |
| Customer relationships | Self-service dashboards, AI support, notifications, service tracking, and reviews |
| Revenue streams | Provider subscriptions, company subscriptions, and premium AI subscriptions |
| Key resources | Web application, SQL database, AI infrastructure, equipment records, and provider network |
| Key activities | Development, AI assistance, equipment management, service coordination, subscriptions, and support |
| Key partners | Technicians, service centers, agents, equipment companies, and business partners |
| Cost structure | Hosting, database, AI compute, integrations, development, maintenance, and support |

## 15. Technology stack

- **Backend:** C#, ASP.NET Core MVC, .NET 10, Entity Framework Core, LINQ, ASP.NET Core Identity.
- **Frontend:** HTML5, CSS3, JavaScript, Razor Views, Bootstrap, and Bootstrap Icons.
- **Database:** Microsoft SQL Server, relational design, and Code First migrations.
- **AI:** Ollama, Gemma 3, local model integration, prompt engineering, conversational AI, and image-assisted troubleshooting.
- **Integrations:** Google Maps, SMTP, MailKit, ClosedXML, QuestPDF, and payment gateway integration.

## 16. System architecture

```text
User Interface → Razor Views → MVC Controllers → Application Services → Entity Framework Core → SQL Server
```

Models represent domain data, Views provide the interface, Controllers handle validation/authorization/workflows, Services encapsulate AI/email/notifications/subscriptions/payments, and EF Core provides data access.

## 17. Database design and relationships

| Parent | Child | Relationship | Purpose |
| --- | --- | --- | --- |
| ApplicationUser | Device | One-to-many | User-owned equipment |
| Company | CompanyLocation | One-to-many | Company sites |
| CompanyLocation | Device | One-to-many | Equipment at each site |
| Device | ServiceRequest | One-to-many | Requests for a device |
| ApplicationUser | ServiceRequest | One-to-many | Customer-created requests |
| Technician / ServiceCenter | ServiceRequest | One-to-many | Assigned provider workflow |
| ServiceRequest | ServiceEstimateItem | One-to-many | Estimate line items |
| ServiceRequest | ServiceInvoiceItem | One-to-many | Invoice line items |
| ServiceRequest | Payment / Receipt | Payment-flow dependent | Confirmed payment outcomes |
| ServiceRequest | Rating / Review | Completion-dependent | Customer feedback |
| ApplicationUser | AIConversation | One-to-many | Private customer conversations |
| AIConversation | AIMessage | One-to-many | Conversation messages |
| AIConversation | AIUsageLog | One-to-many | AI quota tracking |
| SubscriptionPlan | SubscriptionPayment | One-to-many | Plan payment attempts |
| SubscriptionPayment | SubscriptionTransaction | One-to-many | Transaction history |

The central workflow entity is `ServiceRequest`, which connects the customer, device, provider, estimate, invoice, payment outcome, completion state, and review. AI conversations remain separate; only the approved summary is used as the request description.

## 18. Main domain entities

`ApplicationUser`, `Device`, `Category`, `Manufacturer`, `Technician`, `ServiceCenter`, `Company`, `CompanyLocation`, `ServiceRequest`, `ServiceEstimateItem`, `ServiceInvoiceItem`, `AIConversation`, `AIMessage`, `AIUsageLog`, `SubscriptionPayment`, and `SubscriptionTransaction`.

## 19. Functional requirements

Registration and authentication, email verification, password recovery, role authorization, equipment and warranty management, AI and image-assisted consultation, request creation/tracking, provider management, company locations, estimates, invoices, payment tracking, subscriptions, notifications, history, ratings, and reporting.

## 20. Non-functional requirements

Security, privacy, usability, responsive layouts, maintainability, reliability during external-service failures, scalability, data integrity, and Arabic/English localization where implemented.

## 21. UI and UX

HOMEmind uses responsive SaaS-style workspaces, shared navigation, role-specific pages, Light Mode, Dark Mode, Arabic and English content, conversational AI, forms, cards, tables, and modal workflows. Target widths include 320px, 375px, 768px, 1024px, 1366px, and 1920px.

Brand colors include Primary Navy `#123B5D`, Dark Navy `#0B2942`, Primary Teal `#2A9D8F`, Light Teal `#72D1C4`, and White `#FFFFFF`.

## 22. Security and authorization

The platform uses ASP.NET Core Identity, role-based authorization, ownership checks, input validation, provider eligibility checks, and protected AI conversations. Secrets such as connection strings, SMTP passwords, and payment credentials must be stored with user secrets or environment variables and never committed to the repository.

## 23. Project structure

```text
Areas/ Controllers/ Data/ Models/ Services/ ViewModels/ Views/ wwwroot/
Program.cs  appsettings.json  HomeMindOrange1.csproj  README.md
```

## 24. Getting started

Prerequisites: .NET 10 SDK, SQL Server, Visual Studio or a compatible IDE, Ollama, and the configured AI model.

```bash
git clone https://github.com/Haya155/HomeMindOrange1.git
cd HomeMindOrange1
dotnet restore
ollama pull gemma3:4b
dotnet run
```

Configure local SQL Server, Ollama, SMTP, Google Maps, and payment settings securely. Open the HTTPS URL shown in the terminal, commonly `https://localhost:7200`. Database initialization and migrations follow the existing application startup configuration.

## 25. Testing and QA

Test registration, login, logout, authorization, all five role cycles, AI conversations, image consultation, summary generation, quota limits, Ollama failure handling, requests, estimates, invoices, Cash and sandbox payment paths, receipts, ratings, navigation, Light/Dark Mode, Arabic/English, responsive widths, console errors, network errors, and ownership boundaries.

Build success alone does not prove runtime success; full regression testing must be run against the final local environment.

## 26. Future enhancements

Improve AI accuracy and image analysis, expand preventive maintenance, enhance company analytics and scheduling, improve payment reconciliation, add automated integration/regression tests, expand multilingual support, prepare production monitoring, and consider a native mobile application.

## 27. Project resources

- [GitHub Repository](https://github.com/Haya155/HomeMindOrange1)
- [Figma Mockup and Wireframe](https://www.figma.com/design/Y5JTY3OI3hNdjhnKm58JSs/Mockup-Wirefame?node-id=0-1)

## Developer

**Haya Ahmad** — Full-Stack Web Development, Orange Coding Academy.

### Project vision

To make equipment maintenance smarter, more organized, and more accessible by connecting digital equipment memory, artificial intelligence, and professional maintenance services in one integrated platform.

**HOMEmind — Smarter Maintenance. Better Decisions.**
