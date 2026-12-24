# HOMEmind

HOMEmind is a smart home-maintenance platform that connects homeowners, devices, AI-assisted diagnosis, technicians, service centers, and companies in one workflow.

## Project overview

HOMEmind helps users:

- Register and remember household devices, warranties, and service history.
- Understand appliance problems through safe AI-assisted conversations.
- Prepare a clear technical handoff for the technician.
- Connect with the appropriate service provider.
- Track service status, invoices, payments, receipts, and ratings.

## Main value

The platform solves a coordination problem: important information is often scattered between the customer, the device, and the service provider. HOMEmind preserves that context so the customer receives a clearer journey and the technician receives a more useful request.

## AI used

The project uses the existing `OllamaService` with the `gemma3:4b` model for:

- Natural Arabic and English conversations.
- Progressive diagnostic questions.
- Safe first checks without recommending hazardous disassembly.
- AI Diagnostic Summaries that capture symptoms, conditions, confirmed checks, possible unconfirmed causes, and what the technician should verify.

The customer reviews and edits the summary before submitting the service request. The technician receives the final approved description rather than the original private conversation.

## Technology

- ASP.NET Core MVC
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- Bootstrap and Bootstrap Icons
- Ollama with `gemma3:4b`
- HTML, CSS, and JavaScript

## Project materials

- [Project documentation](docs/HOMEmind_Documentation.docx)
- [Final committee presentation](docs/HOMEmind_Exact_4_Slides.pptx)
- [Figma mockup and wireframe](https://www.figma.com/design/Y5JTY3OI3hNdjhnKm58JSs/Mockup-Wirefame?node-id=0-1&t=SK247HOeaD9OgqBd-1)

## Business model summary

- **Customers:** Homeowners, technicians, service centers, and companies.
- **Partners:** Independent technicians, authorized service centers, brand agents, and equipment companies.
- **Revenue:** Technician subscriptions, company plans, premium features, and service referrals.
- **Core value:** One trusted home memory, safe first guidance, a clear technician handoff, and end-to-end service visibility.

## Local setup

1. Configure the local SQL Server connection in the existing development settings.
2. Ensure Ollama is running locally with the configured model.
3. Run the project using the existing solution and development profile.
4. Open the local HTTPS URL shown by the development profile.

Do not use production data or real payments during testing.
