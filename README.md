# HOMEmind

### AI-Powered Home Maintenance and Equipment Management Platform

## Project resources

- [Final presentation](docs/HOMEmind_Committee_Clear_Final.pptx)
- [Updated project documentation](docs/HOMEmind_Documentation_Four_Enhancements.docx)
- [Figma mockup and wireframe](https://www.figma.com/design/Y5JTY3OI3hNdjhnKm58JSs/Mockup-Wirefame?node-id=0-1)

## Overview

HOMEmind is a full-stack web platform connecting homeowners, technicians, authorized service centers, companies, and administrators in one digital maintenance workflow. It combines equipment records, warranties, AI troubleshooting, maintenance requests, estimates, invoices, payments, service history, and ratings.

## The problem

Equipment information, warranty documents, maintenance history, and technician contacts are often scattered. Customers and companies also lack clear visibility into service progress, costs, and provider communication.

## The solution

- Register equipment and manage warranty information.
- Understand problems through safe AI assistance.
- Create and track maintenance requests.
- Connect customers with suitable providers.
- Review estimates, invoices, and payment outcomes.
- Keep organized equipment and service history.
- Manage company equipment across multiple locations.

## Users and roles

| Role | Main responsibility |
| --- | --- |
| Individual | Manage household equipment and maintenance services |
| Technician | Receive requests, submit estimates, complete services, and manage history |
| Service Center | Manage authorized repairs, staff, warranty requests, and operations |
| Company Admin | Manage locations, equipment, and maintenance requests |
| Admin | Manage users, providers, plans, requests, payments, and reports |

## Main workflows

### Individual Cycle

Register → Add equipment → Describe the problem or use AI → Review the diagnostic summary → Select a provider → Submit request → Follow service → Review invoice and payment → Rate the service.

### Provider Cycles

Technicians and service centers receive requests, review equipment and problem information, accept or reject work, submit estimates, complete services, and update payment and history records.

### Company Cycle

Companies manage locations and equipment, submit maintenance requests, follow provider work, and keep centralized records and reports.

## AI Assistant

HOMEmind uses Ollama with the local `gemma3:4b` model. It supports Arabic and English conversations, progressive troubleshooting questions, safe checks, image-assisted consultation, possible causes, maintenance guidance, and technical diagnostic summaries.

The customer reviews and edits the summary before sending the request. The provider receives the approved technical description, not the private conversation transcript. AI guidance is preliminary and does not replace professional inspection.

## Business Model Canvas

| Component | HOMEmind model |
| --- | --- |
| Customer segments | Individuals, technicians, service centers, agents, and companies |
| Value proposition | Equipment memory, warranty management, AI guidance, organized services, and maintenance visibility |
| Channels | Web platform, provider onboarding, marketing, and business partnerships |
| Customer relationships | Dashboards, AI assistance, notifications, tracking, and reviews |
| Revenue streams | Provider subscriptions, company subscriptions, and premium AI subscriptions |
| Key activities | Equipment management, AI assistance, provider coordination, subscriptions, and support |
| Key partners | Technicians, service centers, equipment companies, and technology providers |
| Cost structure | Hosting, database, AI infrastructure, integrations, development, and support |

### Initial plans

Independent Technician: 30 JOD/month; Service Center/Agent: 40 JOD/month; Company: 50 JOD/month; AI Free: 5 messages/day; AI Premium: 5 JOD/month and 50 messages/day.

## Technology stack

- **Backend:** C#, ASP.NET Core MVC, .NET 10, Entity Framework Core.
- **Frontend:** Razor Views, HTML, CSS, JavaScript, Bootstrap, and Bootstrap Icons.
- **Database:** Microsoft SQL Server.
- **Authentication:** ASP.NET Core Identity and role authorization.
- **AI:** Ollama and Gemma 3.
- **Integrations:** Google Maps, SMTP/MailKit, ClosedXML, QuestPDF, and payment gateway integration.

## System architecture

```text
Razor Views → MVC Controllers → Application Services → Entity Framework Core → SQL Server
```

Services handle AI, notifications, email, subscriptions, and payments.

## Database relationships

| Table A | Table B | Cardinality | Purpose |
| --- | --- | --- | --- |
| ApplicationUser | Device | 1–M | One user can own many devices |
| Company | CompanyLocation | 1–M | One company can have many locations |
| CompanyLocation | Device | 1–M | One location can contain many devices |
| Category | Device | 1–M | One category can classify many devices |
| Manufacturer | Device | 1–M | One manufacturer can produce many devices |
| Device | ServiceRequest | 1–M | One device can have many service requests |
| ApplicationUser | ServiceRequest | 1–M | One customer can create many requests |
| Technician | ServiceRequest | 1–M | One technician can receive many requests |
| ServiceCenter | ServiceRequest | 1–M | One service center can receive many requests |
| ServiceRequest | ServiceEstimateItem | 1–M | One request can contain many estimate items |
| ServiceRequest | ServiceInvoiceItem | 1–M | One request can contain many invoice items |
| ServiceRequest | Payment / Receipt |1–M | Depends on the payment flow and transaction history |
| ServiceRequest | Rating / Review | 1–1 | A completed request can receive one review |
| ApplicationUser | AIConversation | 1–M | One user can have many AI conversations |
| AIConversation | AIMessage | 1–M | One conversation contains many messages |
| AIConversation | AIUsageLog | 1–M | One conversation can generate usage records |
| SubscriptionPlan | SubscriptionPayment | 1–M | One plan can have many payment records |
| SubscriptionPayment | SubscriptionTransaction | 1–M | One payment can have transaction records |
| Technician | Category | M–M | Technicians can support many categories through the provider-category mapping |
| ServiceCenter | Manufacturer | M–M | Service centers can support many manufacturers through the brand mapping |
| Technician | SubscriptionPlan | M–1 | Many technicians can use one provider plan |
| Company | SubscriptionPlan | M–1 | Many companies can use one company plan |
| ApplicationUser | Role | M–M | Users and roles are connected through the Identity join table |

`ServiceRequest` is the central workflow entity connecting the customer, equipment, provider, estimate, invoice, payment, completion, and review.

## Security and privacy

- ASP.NET Core Identity and role-based access control.
- Ownership checks for equipment, requests, invoices, and conversations.
- Protected customer AI conversations.
- Only the approved diagnostic summary is shared with the provider.
- Sensitive settings belong in user secrets or environment variables.

## Getting started

Requirements: .NET 10 SDK, SQL Server, Visual Studio or another compatible IDE, and Ollama with the configured model.

```bash
git clone https://github.com/Haya155/HomeMindOrange1.git
cd HomeMindOrange1
dotnet restore
ollama pull gemma3:4b
dotnet run
```

Configure local SQL Server, Ollama, SMTP, maps, and payment settings securely. Open the HTTPS URL displayed by the application, commonly `https://localhost:7200`.

## Testing scope

Registration, login, authorization, all five roles, AI conversations, summaries, maintenance requests, estimates, invoices, Cash and sandbox payment flows, receipts, ratings, navigation, Light/Dark Mode, Arabic/English, responsive layouts, and ownership security.

## Project structure

```text
Areas/        Role-specific Controllers and Views
Controllers/  Shared and public Controllers
Data/         DbContext and migrations
Models/       Domain entities
Services/     AI, payment, subscription, email, and support services
Views/        Shared and public Razor Views
wwwroot/      CSS, JavaScript, and static assets
docs/         Documentation and presentation
```

## Developer

**Haya Ahmad** — Full-Stack Web Development, Orange Coding Academy

**HOMEmind — Smarter Maintenance. Better Decisions.**
