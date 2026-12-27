# Economist

ASP.NET Core microservices with EF Core + PostgreSQL, a separate OpenIddict authentication server, and a Vue 3 web UI.

## Structure

- `Server/` — .NET solution and projects
- `Api` — main application API (income/expenses, internal tasks, fixed expenses, user settings and JWT validation)
- `Organization.Api` — organization microservice API (subdivisions, characteristics, their documents and register)
- `Organization.DataAccess` — EF Core model and migrations for the organization database
- `Auth` — separate authentication server based on OpenIddict (OIDC / OAuth 2.0, authorization code + PKCE)
- `Economist.Data` — application data layer (DTOs, services behind interfaces, DI registration)
- `Economist.DataAccess` — EF Core model (DbContext, entities, migrations)
- `Economist.Data.Tests` — unit tests for services (xUnit + EF Core InMemory)
- `Api.Tests` — controller unit tests (xUnit + Moq) and API integration tests (WebApplicationFactory)
- `Economist.slnx` — solution file
- `Client/` — Vue 3 + Vite web UI (subdivisions, income/expense articles and monthly records)
- `Dockerfile`, `Auth.Dockerfile`, `Organization.Dockerfile`, `Client/Dockerfile` / `docker-compose.yml` — containerized run with two PostgreSQL databases

## Authentication

The `Auth` server is a standalone OpenIddict authorization server:

- OIDC discovery is not exposed; endpoints are `/connect/authorize`, `/connect/token`,
  `/connect/userinfo`, `/connect/endsession`.
- Public client `economist-web` (authorization code flow with PKCE, refresh tokens).
- Demo users are seeded: `admin` and `user` with password `Passw0rd!` (see `Seed:DemoPassword`).
- The web UI itself is served only after authentication. Nginx (and the Vite
  dev server) validates the login cookie through `/api/account/me` before
  serving `index.html` or any SPA asset. Anonymous requests are redirected to
  the Auth server's `/login` page with a safe local `ReturnUrl`.
- The hosted login page posts credentials to `/api/account/login`. After the
  redirect back to the SPA, the client obtains an access token through the
  authorization-code flow in a hidden frame, receiving the code via
  `Client/public/auth-callback.html`.
- The API validates JWT access tokens against the Auth server (`Auth:Authority`, `Auth:Audience`).
  All endpoints except `/health` require authentication.

## Monthly income and expenses

- Subdivisions and income/expense articles are managed as separate directories.
- Subdivisions form a tree of groups and elements. Group navigation uses child
  and path endpoints, only element subdivisions can be selected in documents,
  and deleting a group removes its unused subtree.
- An input document (`IncomeExpensesInput`) belongs to one subdivision, one
  calendar date and one document type (income or expense). Income and expense
  inputs are stored as separate documents.
- Input documents store the author and the last editor from the authenticated
  user. Register entries do not contain these audit fields.
- An input line stores only an article and amount. The income/expense type is
  always derived from the selected article and must match the document type;
  input documents and register entries do not store comments.
- Saving an input atomically creates or updates the read-only register
  (`IncomeExpensesRegisterEntry`), with one register entry per input line.
  Both document types feed the same combined register.
- Register entries keep the article type (income or expense) as it was when the
  operation was registered, so later catalog changes do not rewrite history.
- Every register entry has an explicit source document type and document ID.
  The UI distinguishes income inputs, expense inputs, and conditionally fixed
  expenses even when their numeric IDs are equal.
- `GET /api/income-expenses-inputs?year=2026&month=12` returns editable input
  documents; `GET /api/income-expenses-register?year=2026&month=12` returns the
  generated register within strict calendar-month boundaries.
- The UI edits input documents in a modal on the main income/expenses page. The
  read-only register, monthly totals and month/subdivision filters live on a
  separate page linked from the expenses menu group.
- Referenced subdivisions and articles cannot be deleted, and the type of a
  referenced article cannot be changed.

## Subdivision characteristics

- `SubdivisionCharacteristic` is the directory of numeric characteristics. Each
  item has a name and an optional unit of measure, for example `Площадь` and `м²`.
- A characteristic value is never edited directly in the directory or register.
  A `SubdivisionCharacteristicDocument` contains one or more subdivision /
  characteristic pairs, their numeric values, and an effective date.
- Saving a document creates or updates the corresponding
  `SubdivisionCharacteristicRegisterEntry` records in the same database
  transaction. A pair can have only one value for the same effective date.
- Documents store the user who created them and the user who last edited them.
  These audit fields belong to the document only and are not copied to the register.
- `GET /api/subdivision-characteristic-register?asOfDate=2026-12-25` returns the
  latest value effective on that date for every subdivision / characteristic
  pair. Without `asOfDate`, the endpoint returns the complete history.
- The UI at `/subdivision-characteristics` combines the characteristic
  directory, editable documents, and the register with an as-of-date view.

## Internal task performance

- `SubdivisionTaskPerformanceDocument` records a monthly fact: one executor
  subdivision performed tasks for one or more recipient subdivisions.
- The document currently stores only the month, executor, and recipients. It
  does not store task descriptions or amounts.
- A subdivision cannot be both executor and recipient, and only one document
  per executor and month is allowed. This keeps later cost calculations
  unambiguous.
- The UI at `/subdivision-task-performance` lists documents by month and edits
  them in a compact modal form.
- Executor and recipient pickers show the five subdivisions used most recently
  and allow searching the complete directory by name.

## Conditionally fixed expenses

- A `ConditionallyFixedExpenseDocument` stores an operation date, one expense
  article, an allocation basis characteristic, a total amount, and one or more
  recipient subdivisions.
- On save, the service takes each subdivision's latest characteristic value
  effective on the document date and distributes the total proportionally.
  Amounts are rounded to kopecks with the remainder assigned deterministically
  so their sum always equals the document total.
- Each allocation is written to the combined income/expense register as an
  expense. Register entries point to either an input line or a fixed expense
  allocation and retain the characteristic value snapshot used for the split.
- Editing or deleting the document synchronously recalculates or removes its
  generated register entries.

## Document identifiers

- All document primary keys and document references use 64-bit unsigned
  `ulong` values, stored as PostgreSQL `numeric(20,0)`.
- The upper 10 bits (`63..54`) store `DocumentType`; bits `53..0` store the
  local document number. All 1024 type codes are available because document
  IDs are treated as a bit field rather than a positive sequential number.
- `DocumentIdService` allocates encoded IDs and extracts the type and local
  number. Counters are persisted per document type in `DocumentIdSequences`.
- `DocumentNumberService` assigns a human-readable number consisting of a
  two-letter Russian prefix and a six-digit sequence: `ВД`, `ВР`, `УП`, `ХР`, or
  `ЗД`. Counters are stored per calendar year and prefix, reset on January 1,
  and issued numbers are uniquely registered in `DocumentNumberRegistries`.
- The `DocumentType` enum currently covers income/expense inputs,
  conditionally fixed expenses, characteristic documents, and internal task
  performance documents.
- 64-bit document IDs are serialized as JSON strings so browsers do not lose
  precision after parsing JavaScript numbers.

## Docker

```bash
docker build -t economist-api:dev -f Dockerfile .
docker build -t economist-auth:dev -f Auth.Dockerfile .
docker build -t economist-organization:dev -f Organization.Dockerfile .
docker build -t economist-client:dev -f Client/Dockerfile Client
docker compose up -d --no-build
```

- API: http://localhost:8080 (OpenAPI at http://localhost:8080/openapi/v1.json in Development)
- Organization API: http://localhost:8082
- Auth: http://localhost:8090
- UI: http://localhost:8081 (nginx serves the SPA and proxies `/api`, `/connect` and `/api/account`)

## Run locally

```bash
# Auth server (http://localhost:5034)
cd Server/Auth && dotnet run

# Organization microservice (http://localhost:5035)
cd Server/Organization.Api && dotnet run

# API (http://localhost:5033)
cd Server/Api && dotnet run

# Client (http://localhost:5173)
cd Client && npm install && npm run dev
```

The Vite dev server also checks `/api/account/me` before serving the UI, proxies
`/connect` and `/api/account` to the Auth server, and proxies `/api` to the API.

## Organization microservice

- The organization service owns subdivisions, characteristics, characteristic documents and the characteristic register in a separate `organizations` PostgreSQL database.
- The web client calls it through `/organization-api`, which nginx and Vite proxy to the organization service with the user's JWT.
- The main API resolves subdivisions, characteristics and characteristic values through `IOrganizationDirectoryClient`. Production uses an HTTP client and forwards the current user's authorization header.
- Main documents keep subdivision and characteristic identifiers plus name snapshots, but no database foreign keys cross the service boundary.
- During this first extraction phase, legacy organization tables and endpoints remain in the main database and codebase for rollback and compatibility. Active client and document workflows use the new microservice.

## UI workspaces (BFF)

- Each page loads its screen model with one request under `/api/workspaces/...`.
- The main API is the only service called by these loaders. It obtains organization data through `IOrganizationDirectoryClient`, combines it with local articles, documents and registers, and returns a ready-to-render response.
- Income/expenses, the income/expenses register, articles hierarchy, subdivisions hierarchy, characteristics, internal task performance and conditionally fixed expenses have dedicated workspace endpoints.
- Save, update and delete operations remain explicit commands; JavaScript no longer assembles reference data from multiple services before opening a screen.

## Organization cache

- A shared Redis container is available to the services for distributed caching.
- `Organization.Api` caches subdivision reads, characteristic reads, characteristic documents and characteristic register queries for 10 minutes.
- Cache keys are versioned with `organization:cache:version`. Every subdivision, characteristic, characteristic document or register mutation writes a new version, so subsequent reads immediately use a fresh namespace.
- Readers that started before a mutation may only populate the previous versioned namespace. Those entries are no longer selected and expire by TTL.
- If Redis is temporarily unavailable, organization reads fall back to PostgreSQL and continue working without cache.

## Tests

```bash
dotnet test Server/Economist.slnx
```
