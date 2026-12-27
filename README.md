# Baken

NIS2 compliance for Belgian SMEs: incidents with their legal deadlines, a CyberFundamentals
self-assessment, supplier questionnaires and an audit trail that can prove it wasn't changed.

*Baken* is Dutch for "beacon". Belgium's NIS2 law of 26 April 2024 applies to thousands of companies,
many of them without a security team. When something goes wrong they have **24 hours** to send an early
warning to the Centre for Cybersecurity Belgium (CCB), and they have to be able to show at any time
which measures they took. In practice that lives in spreadsheets and mailboxes, exactly where you can't
find it at three in the morning. Baken puts it in one place and watches the clock.

## What it does

- **Incidents** from the first signs to the final report. Baken checks the impact against the CCB's
  criteria for a *significant* incident (20% of users without service for an hour, a loss above
  € 250,000 or 5% of turnover, ...), but a person decides and writes down why.
- **Legal deadlines**, calculated from the moment the company became aware: early warning within 24
  hours, notification within 72 (24 for trust service providers), final report one month later, and
  a progress report when the incident is still going on by then.
- **Reminders** by e-mail in Dutch, French or English, halfway, shortly before and after each deadline.
  They stop by themselves when the report is recorded.
- **Draft reports** made from what is already known, ready to complete and send through the
  [CCB's portal](https://notif.safeonweb.be).
- **Self-assessment** for CyberFundamentals 2025, level Basic: 34 controls, 13 of them key measures,
  scored the way the CCB's own spreadsheet does it. Evidence files go with the control they prove.
- **Action plan** with one action for every control below target, key measures first.
- **Suppliers** answer a security questionnaire through a personal link, without an account. Their
  score and how much you depend on them give the risk.
- **Audit report** as a PDF, for the management, a customer or an inspector.
- **Multi-tenant**: every company signs in with its own Microsoft Entra ID directory and only ever
  sees its own data.

## Architecture

```mermaid
flowchart LR
    Browser[React app] -->|Entra ID token| Api[ASP.NET Core API]
    Supplier[Supplier] -->|one-time link| Api
    Api --> Db[(SQL Server<br/>row-level security<br/>audit ledger)]
    Api --> Evidence[(Blob Storage<br/>evidence)]
    Api -->|outbox| Queue{{Storage queue}}
    Queue --> Workflow[Durable Function:<br/>one workflow per incident]
    Workflow -->|managed identity| Api
    Workflow --> Mail[Reminder e-mail]
    Timer[Function: every night] -->|save digest| Api
    Api --> Digests[(Blob Storage<br/>write-once digests)]
```

What happens around a deadline:

1. Someone records that an incident is significant. The incident and a message for the queue are saved
   in the same transaction.
2. The message starts a workflow for that incident, or wakes up the one that is already running.
3. The workflow asks the API for the next reminder and sleeps until then. This can take weeks and costs
   nothing meanwhile.
4. When it wakes up it asks again: did someone send the report in the meantime? If not, it sends the
   e-mail and records it with the incident.

## Security

Security is the subject of this application, so it had to be good at it itself.

| Risk | Measure |
|---|---|
| A bug shows one company the data of another | EF Core filters on the tenant, and **row-level security** in SQL Server refuses the row even when a query forgets to |
| Someone with access to the database rewrites history | The audit trail is an **append-only ledger table**. Every night its hash goes to **write-once storage**, and *Check integrity* compares the two |
| A stolen database backup contains working supplier links | Only the SHA-256 hash of a token is stored. A link works once and expires |
| Supplier links end up in access logs | The token is in the part of the address behind `#`, which browsers never send, and travels in a header |
| A malicious file is uploaded as evidence | The content decides the file type, not the name. Files are stored under a random name and only sent as a download |
| Any Entra ID directory in the world can get a token for a multi-tenant app | Only the directories in `Authentication:AllowedTenants` are let in. An empty list lets nobody in |
| Someone keeps guessing links or floods the API | Rate limits per user, and stricter ones per address for the public questionnaire |
| Secrets leak from configuration | There are none: Azure services are reached with managed identities, and GitHub signs in with OpenID Connect |
| The API itself is compromised | Its database role can't change the schema, switch off row-level security or edit the ledger ([api-role.sql](infra/sql/api-role.sql)) |

Three roles keep the work apart:

| Role | Can do |
|---|---|
| `Compliance.Officer` | Everything |
| `Incident.Responder` | Read everything except the audit trail, handle incidents |
| `Compliance.Auditor` | Read everything including the audit trail, change nothing |

`Baken.Automation` is a fourth role, for the identity of the functions only.

## Design choices

- **Modular monolith with vertical slices.** One API is enough for this amount of traffic. Each use case
  (`RegisterIncident`, `RecordReport`, ...) is a small file with its request, endpoint and handler.
  The rules live in the domain classes and are tested without any infrastructure.
- **Durable Functions** for the reminders. A deadline is a process that waits for days and has to survive
  restarts. A scheduled job that scans all incidents would work too, but "wait until then, unless
  something changes" is exactly what a durable workflow says in a few lines.
- **The workflow doesn't know the deadlines.** It only knows the incident's id and asks the API when it
  wakes up. The rules stay in one place, and an old workflow can't act on outdated data.
- **Transactional outbox** between the database and the queue: no deadline is lost when the queue is
  unreachable for a moment. Messages can arrive twice, so the workflow is safe to wake up twice.
- **The software advises, people decide.** Whether an incident is significant has legal consequences.
  Baken shows which criteria are met and keeps the reasoning of the person who decided.
- **Belgian time.** "One month later" and "today" follow the Belgian calendar, also when the clocks change.
- **One row per insert statement.** EF Core combines larger inserts into a `MERGE`, which SQL Server
  refuses on a ledger table. The saves are small, so batching is simply off.

## Tech stack

| Area | Choice |
|---|---|
| Backend | .NET 10, ASP.NET Core Minimal APIs, EF Core 10 |
| Database | SQL Server 2022 / Azure SQL: ledger tables, row-level security |
| Serverless | Azure Durable Functions (isolated worker): queue trigger, timers |
| Storage | Azure Blob Storage with an immutability policy, Storage queues |
| Security | Microsoft Entra ID, multi-tenant app with app roles, managed identities |
| Documents | QuestPDF |
| Frontend | React 19, TypeScript, Vite, TanStack Query, MSAL |
| Observability | OpenTelemetry to the Aspire dashboard or Application Insights |
| Infrastructure | Bicep: App Service, Azure SQL, Functions (Flex Consumption), Communication Services, Static Web Apps |
| Quality | xUnit, Shouldly, Testcontainers, Vitest, Testing Library, oxlint, GitHub Actions |

## Running it locally

Requirements: Docker. For development outside containers also the .NET 10 SDK and Node.js 22.

```bash
docker compose up --build
```

- App: http://localhost:5173 (no sign-in needed, switch between the three roles at the bottom left)
- Reminder e-mails: http://localhost:8025
- Traces and logs: http://localhost:18888

A tour of ten minutes:

1. Fill in the *Company profile*. The turnover decides the financial threshold.
2. Register an incident with a detection time of **13 hours ago**, tick *malicious* and *severely disrupted*
   under *Impact*, save, and record that it is significant.
3. Half of the first 24 hours has passed, so the first reminder arrives at http://localhost:8025 within a
   minute. Record the early warning and see the next deadline take over.
4. Start a *Self-assessment*, answer some controls low, and let the *Action plan* add actions for the gaps.
5. Add a supplier, create a questionnaire link and open it in a private window.
6. Switch to the auditor, open the *Audit trail*, check its integrity and download the report.

### Developing

Run the infrastructure from compose and the rest from your IDE or the command line. In Development the API
uses demo sign-in and creates its own database.

```bash
docker compose up -d sqlserver storage mail telemetry
dotnet run --project src/Baken.Api                      # http://localhost:5200/scalar
cd src/Web && npm install && npm run dev                # http://localhost:5173
```

For the functions, copy `src/Baken.Functions/local.settings.example.json` to `local.settings.json` and run
`func start` in that folder (needs the Azure Functions Core Tools).

## Tests

```bash
dotnet test                     # needs Docker: the API tests run against a real SQL Server and Azurite
cd src/Web && npm test
```

- **Domain**: deadlines (also around the change to summer time), CCB criteria, scoring, risk.
- **API**: complete scenarios over HTTP. They also check that another company gets a 404, that raw SQL can't
  read another tenant's rows, and that the ledger refuses an update.
- **Functions**: the reminder workflow and the e-mails in three languages.
- **Web**: what each role sees, the questionnaire, and the conversations with the API.

## Deploying to Azure

1. In Entra ID, register a **multi-tenant** API app with the app roles `Compliance.Officer`,
   `Incident.Responder`, `Compliance.Auditor` and `Baken.Automation`, and a SPA app that requests the API's
   scope.
2. Fill in [`infra/main.bicepparam`](infra/main.bicepparam) and list the customer directories in
   `allowedTenants`.
3. Create an identity for the pipeline with a federated credential for this repository. It needs *Contributor*
   and *Role Based Access Control Administrator* on the resource group. Set the repository variables listed at
   the top of [`deploy.yml`](.github/workflows/deploy.yml).
4. Push to `main`: CI builds and tests, then the deploy workflow provisions the infrastructure, migrates the
   database and publishes the API, the functions and the web app.
5. Give the managed identity of the function app the app role `Baken.Automation`, so it may ask for reminders.
6. When the retention period is final, lock the immutability policy of the container `ledger-digests`.

## Project layout

```
src/
  Baken.Domain/           rules: incidents and deadlines, assessment, actions, suppliers
  Baken.Contracts/        what the API and the functions agree on
  Baken.Infrastructure/   EF Core, row-level security, audit ledger, outbox, file storage
  Baken.Reporting/        the PDF report
  Baken.Api/              endpoints, one file per use case
  Baken.Functions/        reminder workflow, e-mails, nightly digest
  Web/                    React frontend
tests/                    unit and integration tests
infra/                    Bicep templates and the database role of the API
```

## Limits

- Only level **Basic** of CyberFundamentals. *Important* and *Essential* have more controls and extra rules.
- The CCB's portal has no API: reports are sent there by hand and recorded in Baken.
- The criterion for **recurring** incidents (several small ones that together are significant) isn't checked.
  Digital service providers fall under Implementing Regulation (EU) 2024/2690, with other thresholds.
- GDPR notifications to the Data Protection Authority are mentioned but not tracked.
- The web app is in English only, the e-mails are in three languages.
- The control texts are my own summary. The official wording is in the CCB's documents.
- QuestPDF is free for companies with less than USD 1 million in revenue, others need a licence.
- This is a tool, not legal advice.

## Sources

- [CCB, NIS2 incident notification guide v1.3](https://ccb.belgium.be/sites/default/files/2025-08/NIS2_Notification_guide_v1.3-EN.pdf):
  criteria, deadlines and content of the reports
- [CyberFundamentals framework](https://cyfun.eu): controls, key measures and the scoring tool
- Belgian law of 26 April 2024 on the cybersecurity of network and information systems (NIS2 law)
