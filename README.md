# JobAssistant

JobAssistant is a web app and API that matches a candidate's profile against job descriptions and writes the application for you. For each job it produces:

- a **fit report**: a score with the reason for every point, based on evidence from the profile
- a **structured resume**, tailored to the job
- a **structured cover letter**

It can also import a profile from a PDF resume and search for matching jobs on a schedule. A person approves imported profiles, jobs found by a search and applications with a poor fit before they go any further. Every user has an account and only sees their own data. The language model runs locally through [Ollama](https://ollama.com), so profiles are not sent to a cloud AI service.

## Contents

- [Quick start](#quick-start)
- [How it works](#how-it-works)
- [Architecture](#architecture)
- [API reference](#api-reference)
- [Configuration](#configuration)
- [Logs and metrics](#logs-and-metrics)
- [Development](#development)
- [Privacy and security](#privacy-and-security)
- [Known limits](#known-limits)
- [Troubleshooting](#troubleshooting)

## Quick start

You need [Docker](https://www.docker.com) and [Ollama](https://ollama.com). The [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org) are only needed for development.

1. **Get the model.** The default is a 14B model, a download of about 9 GB. A smaller one can be [configured](#configuration), at the cost of quality.

   ```bash
   ollama pull qwen2.5:14b
   ```

2. **Choose a database password.** Create a file named `.env` in the root of the repository. SQL Server requires at least 8 characters from three of these groups: uppercase letters, lowercase letters, digits and symbols.

   ```bash
   SA_PASSWORD=<your password>
   ```

3. **Start the app, the API and the database.** The database is created and migrated at startup.

   ```bash
   docker compose up --build
   ```

4. **Open [http://localhost:4200](http://localhost:4200)**, create an account, and add a profile. You can type it in or import a PDF resume. Then submit a job, or start a search.

### Use the API directly

The API is at `http://localhost:8080`. This does the same with `curl`:

1. **Create an account and log in.** The password needs at least 8 characters, with an uppercase letter, a lowercase letter, a digit and a symbol.

   ```bash
   curl -X POST http://localhost:8080/api/account/register \
     -H "Content-Type: application/json" \
     -d '{ "email": "jane.doe@example.com", "password": "<your password>" }'

   curl -X POST http://localhost:8080/api/account/login \
     -H "Content-Type: application/json" \
     -d '{ "email": "jane.doe@example.com", "password": "<your password>" }'
   ```

   Copy the `accessToken` from the response. It is valid for an hour.

   ```bash
   export TOKEN=<accessToken>
   ```

2. **Create a profile.** The response is its id.

   ```bash
   curl -X POST http://localhost:8080/api/profiles \
     -H "Authorization: Bearer $TOKEN" \
     -H "Content-Type: application/json" \
     -d '{
       "name": "Jane Doe",
       "email": "jane.doe@example.com",
       "location": "Lisbon, Portugal",
       "summary": "Backend engineer focused on APIs",
       "experienceItems": [{
         "employer": "Contoso",
         "title": "Backend Engineer",
         "fromDate": "2019-01-01",
         "description": "Built the billing API and moved it to Azure",
         "technologies": ["C#", "SQL Server", "Azure"]
       }],
       "skills": [{ "name": "C#", "proficiency": "Advanced" }]
     }'
   ```

3. **Submit a job.** The API answers right away with a `referenceId` and does the work in the background.

   ```bash
   curl -X POST http://localhost:8080/api/job-applications \
     -H "Authorization: Bearer $TOKEN" \
     -H "Content-Type: application/json" \
     -d '{
       "candidateProfileId": "<profile id>",
       "jobDescription": "Backend engineer. Required: C#, SQL Server. Nice to have: Azure."
     }'
   ```

4. **Follow the progress and download the documents.**

   ```bash
   curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/job-applications/<referenceId>
   curl -OJ -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/job-applications/<referenceId>/documents/Resume
   ```

[`JobAssistant.API.http`](src/JobAssistant.API/JobAssistant.API.http) has a ready-made request for the whole walkthrough, including searches and PDF import. It points at port 5227, which is used when the API runs outside Docker; change `@HostAddress` to `http://localhost:8080` for Docker.

## How it works

### Job applications

```mermaid
stateDiagram-v2
    state "Pending: matching" as Pending
    state "Approved: writing" as Approved
    [*] --> Pending: job submitted or found by a search
    Pending --> Approved: submitted, score above 50
    Pending --> AwaitingApproval: submitted, score 50 or lower
    Pending --> AwaitingApproval: found by a search, score above 50
    Pending --> NotMatched: found by a search, score 50 or lower
    Pending --> Failed: error
    AwaitingApproval --> Approved: a person approves
    AwaitingApproval --> Rejected: a person rejects
    Approved --> Completed: documents written
    Approved --> Failed: error
```

1. **Analysis.** The model extracts up to 10 requirements from the job description and marks each as required or optional.
2. **Matching.** The profile is split into numbered facts (`F1`, `F2`, ...). For each requirement the model gives a verdict and cites the facts that support it. The code looks up the cited facts, so evidence cannot be invented.
3. **Scoring.** The code calculates the score; the model does not.
4. **Writing.** The model writes the wording of the resume and cover letter. Names, employers, job titles, dates, education and languages are copied from the profile by code.
5. **Fact check.** Every statement is checked against the facts. If something is unsupported, the text is rewritten once with corrections.

#### How the score is calculated

| Verdict | Required | Optional |
|---|---|---|
| Met | 3 | 1 |
| Partial | 1.5 | 0.5 |
| Missing, or no evidence | 0 | 0 |

The score is the percentage of the available points. A score of 75 or more is `Strong`, 51 to 74 is `Possible` and 50 or less is `Weak`.

#### What happens to unsupported statements

- **In the resume** they are removed. The profile's own text is used where nothing else is left.
- **In the cover letter** they stay, and the draft gets the status `InReview`. `validationReport.issues` lists what to check before you send it.

A draft without unsupported statements gets the status `Approved`. This is the status of the draft, which is separate from the status of the application.

### Importing a profile from a PDF

```mermaid
sequenceDiagram
    actor User
    participant API
    participant Worker as Background worker
    participant Model as Ollama

    User->>API: Upload PDF
    API->>API: Read the text and check the limits
    API-->>User: 202 Accepted with the import id
    Worker->>Worker: Take out email and phone
    Worker->>Model: Text without email and phone
    Model-->>Worker: Structured profile
    Worker->>Worker: Compare with the PDF and save a draft with warnings
    User->>API: Get the import and the draft
    User->>API: Correct the draft
    User->>API: Approve the draft
    Note over User,API: Only now can the profile be used
```

Skills, technologies and languages that are not in the PDF are left out. Other values that do not match the text are kept and reported as warnings, and so are assumptions: an unstated skill level becomes `Intermediate`, and a date with only a year becomes January of that year. **Check the warnings before you approve**, because these values end up in your applications.

A PDF can have up to 10 MB, 15 pages and 20,000 characters. Scanned and password-protected files are not supported.

### Job searches

A search runs right away and then every `intervalHours`, until it is deactivated. Each run:

1. gets the remote jobs [Jobicy](https://jobicy.com) published in the last seven days for the query
2. skips jobs that were already evaluated for the profile, and ranks the rest by how well they fit the candidate's job titles and skills
3. matches the best ones until `maxResults` (5 by default) have a score above 50, or `MaxEvaluationsPerRun` is reached

The matches wait for approval, and documents are only written for the ones you approve. If a run fails, it is repeated after 15 minutes and `lastError` shows the reason.

> Jobicy's terms ask you to credit Jobicy and link to the original listing wherever a job is shown. The link is in `sourceUrl`.

## Architecture

The diagrams follow the [C4 model](https://c4model.com), which describes a system at increasing levels of detail. The fourth level, code, is left out because the source shows it better.

### Level 1: System context

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 420}}}%%
flowchart TB
    user(["<b>Job seeker</b><br/>[Person]<br/>Manages profiles, submits jobs<br/>and approves results"])
    system["<b>JobAssistant</b><br/>[Software system]<br/>Matches profiles against jobs and<br/>writes resumes and cover letters"]
    ollama["<b>Ollama</b><br/>[External system]<br/>Runs the language model locally"]
    jobicy["<b>Jobicy</b><br/>[External system]<br/>Public listings of remote jobs"]

    user -->|"Uses in the browser<br/>[HTTP]"| system
    system -->|"Extracts, matches, writes<br/>and checks text with<br/>[HTTP]"| ollama
    system -->|"Searches jobs in<br/>[HTTPS, JSON]"| jobicy

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef internal fill:#1168bd,stroke:#0b4884,color:#fff
    classDef external fill:#6b6b6b,stroke:#4d4d4d,color:#fff
    class user person
    class system internal
    class ollama,jobicy external
```

### Level 2: Containers

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 420}}}%%
flowchart TB
    user(["<b>Job seeker</b><br/>[Person]"])

    subgraph boundary["JobAssistant"]
        web["<b>Web app</b><br/>[Container: Angular, served by nginx]<br/>Pages in the browser; nginx passes<br/>requests for /api on to the API"]
        api["<b>API</b><br/>[Container: ASP.NET Core, .NET 10]<br/>REST endpoints and background workers<br/>in one process"]
        db[("<b>Database</b><br/>[Container: SQL Server 2022]<br/>Users, profiles, imports, applications,<br/>reports, drafts and searches")]
        grafana["<b>Dashboard</b><br/>[Container: Grafana with Loki,<br/>Prometheus and Tempo]<br/>Logs, metrics and traces"]
    end

    ollama["<b>Ollama</b><br/>[External system]<br/>qwen2.5:14b by default"]
    jobicy["<b>Jobicy</b><br/>[External system]"]

    user -->|"Uses<br/>[HTTP]"| web
    web -->|"Calls<br/>[HTTP, JSON]"| api
    api -->|"Reads and writes<br/>[EF Core]"| db
    api -->|"Reports to<br/>[OpenTelemetry]"| grafana
    api -->|"Sends prompts to<br/>[HTTP]"| ollama
    api -->|"Gets listings from<br/>[HTTPS, JSON]"| jobicy

    classDef person fill:#08427b,stroke:#052e56,color:#fff
    classDef internal fill:#438dd5,stroke:#2e6295,color:#fff
    classDef external fill:#6b6b6b,stroke:#4d4d4d,color:#fff
    class user person
    class web,api,db,grafana internal
    class ollama,jobicy external
    style boundary fill:none,stroke:#888,stroke-dasharray:5 5
```

Word documents are not stored: they are created from the structured content in the database when they are downloaded.

### Level 3: Components of the API

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 420}}}%%
flowchart TB
    web["<b>Web app</b><br/>[Container: Angular]"]

    subgraph boundary["API"]
        accounts["<b>Accounts</b><br/>ASP.NET Core Identity: registers<br/>users, issues and checks tokens"]
        controllers["<b>Controllers</b><br/>REST endpoints"]
        handlers["<b>Handlers</b><br/>One per use case: validate and<br/>save requests, record decisions"]
        queue["<b>WorkQueue</b><br/>In-memory queue"]
        consumer["<b>WorkConsumer</b><br/>Processes several items<br/>at the same time"]
        scheduler["<b>JobSearchScheduler</b><br/>Runs the searches that are due,<br/>one at a time"]
        importer["<b>ProfileImportProcessor</b><br/>Turns PDF text into a draft profile"]
        processor["<b>ApplicationJobProcessor</b><br/>Moves an application through<br/>matching and writing"]
        runner["<b>JobSearchRunner</b><br/>Finds and ranks listings"]
        writer["<b>ApplicationWriter</b><br/>Writes and fact-checks<br/>the documents"]
        matcher["<b>JobMatcher</b><br/>Creates the fit report"]
        agents["<b>Agents</b><br/>One prompt each: extraction, analysis,<br/>matching, writing and review"]
    end

    ollama["<b>Ollama</b><br/>[External system]"]
    jobicy["<b>Jobicy</b><br/>[External system]"]

    web --> accounts -->|"who the user is"| controllers --> handlers
    handlers -->|adds work| queue
    queue -->|hands out work| consumer
    consumer --> importer
    consumer --> processor
    processor --> writer
    processor --> matcher
    scheduler --> runner --> matcher
    importer --> agents
    writer --> agents
    matcher --> agents
    agents --> ollama
    runner --> jobicy

    classDef internal fill:#438dd5,stroke:#2e6295,color:#fff
    classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
    classDef external fill:#6b6b6b,stroke:#4d4d4d,color:#fff
    class web internal
    class accounts,controllers,handlers,queue,consumer,scheduler,importer,processor,runner,writer,matcher,agents component
    class ollama,jobicy external
    style boundary fill:none,stroke:#888,stroke-dasharray:5 5
```

The handlers, the processors and `JobSearchRunner` also use the database, which is left out to keep the diagram readable.

- **Requests are never blocked by the model.** They are saved, queued and answered with `202 Accepted`. `WorkConsumer` processes up to `MaxConcurrency` items at the same time.
- **Data is separated in one place.** `InfrastructureDbContext` adds the owner to everything that is saved and filters every query by the current user. Without a user it returns nothing. Background work acts as the owner of the item it processes.
- **Restarts lose no work.** The queue is only in memory, but the status is in the database. Unfinished work is queued again at startup.

### Project structure

The code is organized by feature. Each feature has a folder with the same name in every project, so everything about it is easy to find:

| Feature | What it does |
|---|---|
| `Accounts` | Register, log in and issue tokens. Only in Infrastructure and API, because ASP.NET Core Identity does the work. |
| `Profiles` | Create, edit and approve profiles |
| `ProfileImports` | Turn a PDF into a draft profile |
| `JobApplications` | Match a job, write the documents, record decisions |
| `JobSearches` | Find jobs on a schedule |

Features only depend on each other in one direction: `JobSearches` uses `JobApplications` and `Profiles`; `JobApplications` and `ProfileImports` use `Profiles`.

Inside a feature, every use case has its own folder with a handler and whatever only that use case needs. Background work is grouped by what it does:

```text
src/JobAssistant.Application/Features/JobApplications/
├── Commands/                       Use cases that change something
│   ├── SubmitApplication/          Handler and validator
│   ├── ApproveApplication/
│   └── RejectApplication/
├── Queries/                        Use cases that only read
│   ├── GetApplication/
│   ├── GetDocument/
│   └── ListApplications/
├── Matching/                       Creates the fit report
├── Writing/                        Writes and fact-checks the documents
├── ApplicationJobProcessor.cs      Runs matching and writing in the background
└── JobApplicationsFeature.cs       Registers the feature's services
```

The projects keep the technical boundaries of Clean Architecture: dependencies only point inwards, towards the domain.

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 420}}}%%
flowchart LR
    api["<b>API</b><br/>Controllers, workers"] --> infrastructure["<b>Infrastructure</b><br/>EF Core, Ollama,<br/>PDF, Word, Jobicy"]
    api --> application["<b>Application</b><br/>Use cases, agents,<br/>validators"]
    infrastructure --> application
    application --> domain["<b>Domain</b><br/>Entities, rules"]
```

| Project | Per feature | Shared |
|---|---|---|
| [`JobAssistant.Domain`](src/JobAssistant.Domain) | Entities with their rules, such as status changes and scoring | `Common`: the base class for everything that belongs to a user |
| [`JobAssistant.Application`](src/JobAssistant.Application) | Handlers, agents with their prompts, validators, and interfaces for everything external | `Common`: results, current user, model access, work queue, database context |
| [`JobAssistant.Infrastructure`](src/JobAssistant.Infrastructure) | Database configuration, PDF reader, Word documents, Jobicy | `Persistence` with the migrations, `Llm`, `Work` |
| [`JobAssistant.API`](src/JobAssistant.API) | Controller, requests, account setup, search scheduler | `Common`: base controller, background worker |

[`JobAssistant.Web`](src/JobAssistant.Web) is the Angular app. It is part of the solution, but only uses the API over HTTP. Its `src/app/features` has the same features as the .NET projects; `layout` has the page frame and `shared` what several features use.

A new kind of data that belongs to a user has to inherit from `OwnedEntity`; the rest is automatic.

To add a use case, create its folder with a handler, register the handler in the feature's `...Feature.cs` file and add an action to the controller. [`CLAUDE.md`](CLAUDE.md) describes the coding conventions.

## API reference

In Development the OpenAPI document is at `/openapi/v1.json`. Errors use the [problem details](https://www.rfc-editor.org/rfc/rfc7807) format. Enum values are sent as text, for example `"Advanced"`.

Every request except those to create an account and log in needs the header `Authorization: Bearer <accessToken>`, or the login cookie that the web app uses. Without a valid login the response is 401. Something that belongs to another user gives the same 404 as something that does not exist.

### Accounts: `/api/account`

These endpoints are the standard ones of [ASP.NET Core Identity](https://learn.microsoft.com/aspnet/core/security/authentication/identity-api-authorization).

| Method | Path | Description |
|---|---|---|
| `POST` | `/register` | Create an account with an `email` and `password`. |
| `POST` | `/login` | Get an `accessToken`, valid for an hour, and a `refreshToken`, valid for 14 days. Five wrong passwords lock the account for five minutes. |
| `POST` | `/login?useCookies=true` | Log in with a cookie that scripts cannot read, for use in a browser. |
| `POST` | `/logout` | Remove the cookie. Tokens stay valid until they expire. |
| `POST` | `/refresh` | Exchange a `refreshToken` for new tokens. |
| `POST` | `/manage/info` | Change the password with `oldPassword` and `newPassword`. |
| `POST` | `/manage/2fa` | Turn two-factor authentication on or off. |

The endpoints that send email (`/forgotPassword`, `/resendConfirmationEmail` and changing the email address) have no effect, because no email service is set up.

### Profiles: `/api/profiles`

| Method | Path | Description |
|---|---|---|
| `POST` | `/` | Create a profile. It is approved right away. |
| `GET` | `/?status=Draft` | List up to 100 profiles, optionally by status: `Draft` or `Approved`. |
| `GET` | `/{id}` | Get a profile. |
| `PUT` | `/{id}` | Replace the whole profile. You can edit the response of the `GET` and send it back. |
| `POST` | `/{id}/approve` | Approve a draft. Returns 400 while required details are missing. |
| `DELETE` | `/{id}` | Delete a draft. Approved profiles cannot be deleted. |

A profile needs a name, at least one experience item and at least one skill.

### Profile imports: `/api/profile-imports`

| Method | Path | Description |
|---|---|---|
| `POST` | `/` | Upload a PDF as the form field `file`. |
| `GET` | `/` | List the 100 newest imports. |
| `GET` | `/{id}` | Get the status (`Pending`, `Completed` or `Failed`), the warnings and the id of the draft. |

```bash
curl -X POST http://localhost:8080/api/profile-imports \
  -H "Authorization: Bearer $TOKEN" \
  -F "file=@resume.pdf;type=application/pdf"
```

### Job applications: `/api/job-applications`

| Method | Path | Description |
|---|---|---|
| `POST` | `/` | Submit a job of up to 20,000 characters. `companyName`, `jobTitle` and `jobUrl` are optional. |
| `GET` | `/?candidateProfileId=&status=` | List the 100 newest applications. Both filters are optional. |
| `GET` | `/{id}` | Get the status, fit report, resume, cover letter and fact check. |
| `POST` | `/{id}/approve` | Approve an application that is `AwaitingApproval`; its documents are then written. |
| `POST` | `/{id}/reject` | Reject an application that is `AwaitingApproval`. |
| `GET` | `/{id}/documents/{type}` | Download a Word document: `FitReport`, `Resume` or `CoverLetter`. |

To see what is waiting for a decision, use `?status=AwaitingApproval`.

### Job searches: `/api/job-searches`

| Method | Path | Description |
|---|---|---|
| `POST` | `/` | Create a search and run it right away. |
| `GET` | `/?candidateProfileId=` | List searches. |
| `GET` | `/{id}` | Get a search, including its last run and error. |
| `POST` | `/{id}/activate` | Start the search again, beginning with a run right away. |
| `POST` | `/{id}/deactivate` | Stop the search. |

| Field | Required | Default | Description |
|---|---|---|---|
| `candidateProfileId` | Yes | | An approved profile |
| `query` | Yes | | A keyword, such as a technology or job title |
| `region` | No | everywhere | A location Jobicy knows, such as `europe` or `portugal` |
| `maxResults` | No | 5 | Matches per run, 1 to 20 |
| `intervalHours` | No | 24 | Time between runs, 1 to 168 |

## Configuration

The defaults are in [`appsettings.json`](src/JobAssistant.API/appsettings.json). Environment variables override them, with `__` in place of `:`, for example `Ollama__Model`.

| Setting | Default | Description |
|---|---|---|
| `Ollama:Model` | `qwen2.5:14b` | The model to use. It has to be installed in Ollama. |
| `Ollama:BaseUrl` | `http://localhost:11434` | Where Ollama runs. |
| `Ollama:TimeoutSeconds` | `300` | The longest a single model call may take. |
| `Ollama:ContextLength` | `16384` | Context window in tokens. Longer prompts are cut off; larger values need more memory. |
| `Processing:MaxConcurrency` | `3` | How many applications and imports are processed at the same time. |
| `JobSearch:MaxEvaluationsPerRun` | `15` | How many listings one run of a search gives to the model. |
| `JobSearch:PollIntervalSeconds` | `15` | How often the API looks for searches that are due. |
| `Jobicy:BaseUrl` | `https://jobicy.com` | Where jobs are searched. |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | none; set in `compose.yaml` | Where logs, metrics and traces are sent. Nothing is sent without it. |
| `ConnectionStrings:DefaultConnection` | local SQL Server | The database. Its password is only a placeholder. |

Ollama decides how many requests it really runs in parallel. Set `OLLAMA_NUM_PARALLEL` for the Ollama server to match `MaxConcurrency` if you have enough memory.

## Logs and metrics

`docker compose up` also starts [Grafana](https://grafana.com/oss/grafana/) in its own container. Open [http://localhost:3000](http://localhost:3000); there is no login. The dashboard shows:

- **Applications, imports and searches:** how many finished or failed, and how long they took
- **Language model:** time, results and tokens of the calls
- **API:** requests, slow endpoints, memory and CPU
- **Logs:** with a filter for the level and a text search

To find out what happened with one job, search the logs for its id, open a line and follow its `trace_id`. The trace shows every model call and database query with its duration.

### AI observability

The dashboard **JobAssistant AI** ([http://localhost:3000/d/jobassistant-ai](http://localhost:3000/d/jobassistant-ai), or the link *AI* at the top of the first one) shows how the model is doing. The names of spans, metrics and events follow the [OpenTelemetry conventions for generative AI](https://github.com/open-telemetry/semantic-conventions-genai) where these cover it, so other tools can read them too. The conventions are still in development, so names can change with package updates.

| Question | Where to look |
|---|---|
| Which agent is slow or fails, and why? | Time per call, Failures. The types are `unavailable`, `timeout`, `invalid_output` and `guardrail_blocked`. |
| Is the model overloaded? | Time to first token, which includes waiting for other calls, and tokens per second |
| Is input being cut off? | Context window used. From 90% on, a warning is logged. |
| Are the answers any good? | Scores. See below. |
| What happened in one job? | Latest agent calls. The trace shows each agent with its guardrails and model call. |
| Did a new prompt help? | The prompt version in traces and logs changes with the text of the prompt |

The app scores answers from 0 to 1 and reports each score as a `gen_ai.evaluation.result` event:

| Score | What it measures |
|---|---|
| `fit_evidence` | Requirements that were assessed, with existing evidence when met |
| `fact_check` | Written statements that the profile supports, for each attempt |
| `extraction_accuracy` | Names, titles, skills and so on of an imported resume that are really in the document |
| `user_decision` | 1 when a user approves a match, 0 when they reject it |

`fact_check` relies on the verdict of the model itself, so treat it as a trend and not as proof.

**To see prompts and answers in the traces,** put `CAPTURE_PROMPTS=true` in `.env` and run `docker compose up -d`. They contain resumes and stay in the traces for 14 days, so turn it off again afterwards.

### Keep and change

Logs and metrics are kept for 30 days and traces for 14 days, in the volume `grafana_data`. To change the dashboard for good, edit it in Grafana, export it as JSON and replace [`dashboard.json` or `ai-dashboard.json`](observability).

To see an API that runs outside Docker as well, set these before you start it:

```bash
export OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 OTEL_SERVICE_NAME=jobassistant-api
```

Only the API reports to the dashboard. For the other containers, use `docker compose logs`.

## Development

### Run the API outside Docker

Start only the database, then run the API with your own password from `.env`:

```bash
docker compose up -d sqlserver

export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=JobAssistantDb;User Id=sa;Password=<your password>;Encrypt=True;TrustServerCertificate=True"
dotnet run --project src/JobAssistant.API
```

The API listens on `http://localhost:5227`.

### Run the web app outside Docker

Install Node.js 26 LTS, for example with `brew install node@26`, and start the API as described above. Then:

```bash
cd src/JobAssistant.Web
npm install
npm start
```

The app is at `http://localhost:4200` and reloads when you change something. It passes requests for `/api` on to `http://localhost:5227`; see `proxy.conf.json`. Stop the `jobassistant.web` container first, because it uses the same port.

`dotnet build` does not build the web app, so the .NET part does not need Node.js.

TypeScript stays at 6.0 because Angular 22 does not support a newer version. Use `npx ng update` to upgrade Angular and TypeScript together.

### Tests

```bash
dotnet test                  # In the root of the repository
npm test -- --watch=false    # In src/JobAssistant.Web
npm run lint
```

| Project | What it tests |
|---|---|
| `JobAssistant.Domain.UnitTests` | Status changes, scoring and editing of profiles |
| `JobAssistant.Application.UnitTests` | Matching, writing, fact checks, imports and validation, with a fake model |
| `JobAssistant.API.IntegrationTests` | The whole API, including that users cannot reach each other's data, against a real SQL Server, with a scripted model and job source |

`JobAssistant.Web` has its tests next to the code, in files that end with `.spec.ts`.

The integration tests need Docker, but not Ollama.

### Continuous integration

[`ci.yml`](.github/workflows/ci.yml) runs on GitHub for every pull request and every push to `master`. It builds the solution and the web app, runs all tests and the linter, and builds both Docker images without publishing them.

It also measures code coverage. The summary is on the page of the run, and the full report is there to download as `coverage-report`. Coverage is only for information: there is no minimum, and it never fails the run.

To create the report yourself:

```bash
dotnet test --settings coverage.runsettings --collect "XPlat Code Coverage" --results-directory TestResults
dotnet tool restore
dotnet reportgenerator "-reports:TestResults/**/*cobertura*.xml" -targetdir:TestResults/report
```

For the web app, use `npm test -- --watch=false --coverage` in `src/JobAssistant.Web`.

### Database migrations

```bash
dotnet ef migrations add <Name> --project src/JobAssistant.Infrastructure --startup-project src/JobAssistant.API --output-dir Persistence/Migrations
dotnet ef database update --project src/JobAssistant.Infrastructure --startup-project src/JobAssistant.API
```

This needs the EF Core tools: `dotnet tool install --global dotnet-ef`. In Development, migrations are applied when the API starts. In other environments you have to apply them yourself.

#### Data from before there were accounts

The `Accounts` migration assigns existing data to a user named `unassigned`. Nobody can log in as that user, so the data is not visible. To hand it over, register an account and run this in the database, with the email of that account:

```sql
DECLARE @owner uniqueidentifier = (SELECT Id FROM Users WHERE Email = '<email>');
DECLARE @unassigned uniqueidentifier = '00000000-0000-0000-0000-000000000000';
UPDATE CandidateProfiles SET OwnerId = @owner WHERE OwnerId = @unassigned;
UPDATE ProfileImports SET OwnerId = @owner WHERE OwnerId = @unassigned;
UPDATE ApplicationSubmissions SET OwnerId = @owner WHERE OwnerId = @unassigned;
UPDATE JobSearches SET OwnerId = @owner WHERE OwnerId = @unassigned;
```

Searches that were active before the migration keep running until they are handed over and deactivated.

### NuGet packages

Versions are managed centrally in [`Directory.Packages.props`](Directory.Packages.props). Project files reference packages without a version.

## Privacy and security

- **Users only see their own data.** This includes profiles, imports, applications, documents and searches. Whoever has access to the database can read everything.
- **Anyone who can reach the API can create an account.** Email addresses are not verified.
- **Use HTTPS outside your own computer.** The Docker setup serves plain HTTP, which exposes passwords and tokens to the network. Put a reverse proxy with a certificate in front of it.
- **The email and phone fields of a profile are never sent to the model.** In a PDF they are recognized by their format, so an unusual one can be missed.
- **Uploaded PDFs are not stored.** Their text is kept until the import has finished and is then deleted.
- **Jobicy only receives the query and region** of a search, no profile data.
- **Logs and traces have no names, documents or prompts,** unless you [turn that on](#ai-observability), but they do have ids. One exception: when the model gives an unusable answer, up to 500 characters of it are logged with the error, and these can quote a resume.
- **The dashboard has no login.** It only accepts connections from your own computer. Set a password before you change that.
- **Job descriptions and resumes are treated as untrusted.** Prompt injection is filtered, but no filter catches everything.

## Known limits

- **Read everything before you send it.** The fact check catches most invented claims, but can miss exaggeration such as "extensive experience". The model can also be generous and count a requirement as partly met on weak evidence; the fit report shows the evidence for each one.
- Drafts cannot be edited or approved in the API. Edit the Word document instead.
- An application cannot be repeated. Submit the job again, for example after changing the profile.
- Jobicy is the only job source and only lists remote jobs.
- A forgotten password cannot be reset, because the API sends no email.
- All users share the model. Many jobs of one user make the others wait.
- Run a single instance of the API. Several would process the same work twice.

## Troubleshooting

| Problem | Solution |
|---|---|
| "The model could not be reached" | Check that Ollama is running and that `ollama list` shows the configured model. |
| "The model did not respond within 300 seconds" | Use a smaller model, lower `Processing:MaxConcurrency` or raise `Ollama:TimeoutSeconds`. |
| Ollama cannot be reached from Docker on Linux | Add `extra_hosts: ["host.docker.internal:host-gateway"]` to `jobassistant.api` in `compose.yaml`, and start Ollama with `OLLAMA_HOST=0.0.0.0`. This makes Ollama reachable from your network, so use a firewall. |
| The `sqlserver` container stops right after starting | The password in `.env` is probably too weak. See `docker compose logs sqlserver`. |
| Login failed for user 'sa' | The password is set when the database volume is first created. Changing `.env` later has no effect on it. |
| 401 on every request | The token is missing or expired. Log in again. This is also needed after the API container is recreated, because the keys that protect the tokens are not kept. |
| 409 when submitting a job or creating a search | The profile is still a draft. Approve it first. |
| An application stays `AwaitingApproval` | It needs your decision: approve or reject it. |
