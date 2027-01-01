# Economist

ASP.NET Core (.NET 11) microservices with EF Core + PostgreSQL, a separate OpenIddict authentication server, and a Vue 3 web UI.

## Structure

- `Server/` — .NET solution grouped into `Authentication`, `Shared` and `Microservices/<Domain>`
- `Server/Shared` — common messaging, legacy data layer and shared tests
- `Server/Microservices` — domain folders containing each API, its DataAccess project and tests
- `Organization.Api` — organization microservice API (subdivisions, characteristics, their documents and register)
- `Organization.DataAccess` — EF Core model and migrations for the organization database
- `Articles.Api` — income/expense articles microservice backed by PostgreSQL and Redis
- `Articles.DataAccess` — EF Core model and migrations for the articles database
- `UserSettings.Api` — user settings microservice and internal CRUD API
- `UserSettings.DataAccess` — EF Core model and migrations for the user settings database
- `FixedExpenses.Api` — conditionally fixed expense document microservice
- `FixedExpenses.DataAccess` — EF Core model and migrations for the fixed expenses database
- `IncomeExpenses.Api` — income/expense input document microservice
- `IncomeExpenses.DataAccess` — EF Core model and migrations for the income/expense database
- `Register.Api` — income/expenses register microservice and Kafka projection consumer
- `Register.DataAccess` — EF Core model and migrations for the register database
- `ServiceProvision.Api` — subdivision service-provision document microservice
- `ServiceProvision.DataAccess` — EF Core model and migrations for the service-provision database
- `ActualServiceQuantities.Api` — actual service quantities and hierarchical services directory microservice
- `ActualServiceQuantities.DataAccess` — EF Core model and migrations for the actual service quantities database
- `ActualServiceQuantitiesRegister.Api` — asynchronous full actual-service register microservice
- `ActualServiceQuantitiesRegister.DataAccess` — EF Core model and migrations for the full actual-service register database
- `ExpenseDistributionRegister.Api` — universal source-recipient expense-distribution register microservice
- `ExpenseDistributionRegister.DataAccess` — EF Core model and migrations for the expense-distribution register database
- `ServiceCostCalculations.Api` — monthly service-cost calculation document microservice
- `ServiceCostCalculations.DataAccess` — EF Core model and migrations for the service-cost calculations database
- `FinancialReports.Api` — read-only financial reporting microservice that combines owning services into ready report contracts
- `Economist.Documents` — shared document types, ID codec, number allocation,
  audit normalization, month validation and JSON converters for 64-bit IDs
- `Economist.Http` — shared authorization forwarding, service-token HTTP handlers
  and current-user helpers
- `Economist.Organization` — shared typed HTTP client for subdivisions and
  subdivision characteristics
- `Economist.Articles` — shared typed HTTP client for the income/expense article directory
- `Economist.Outbox` — shared transactional outbox entity, EF configuration, relay and DI registration
- `Economist.Messaging` — shared integration-event contracts and Kafka topic names
- `Auth` — separate authentication server based on OpenIddict (OIDC / OAuth 2.0, authorization code + PKCE)
- `Economist.Data` — application data layer (DTOs, services behind interfaces, DI registration)
- `Economist.DataAccess` — EF Core model (DbContext, entities, migrations)
- `Economist.Data.Tests` — unit tests for services (xUnit + EF Core InMemory)
- `Articles.Api.Tests` — article cache and invalidation tests (xUnit + EF Core InMemory)
- `UserSettings.Api.Tests` — user settings isolation and validation tests
- `ServiceProvision.Api.Tests` — service-provision document and ready form tests
- `ActualServiceQuantities.Api.Tests` — actual-service document and services directory tests
- `ActualServiceQuantitiesRegister.Api.Tests` — asynchronous actual-service register projection and workspace tests
- `ExpenseDistributionRegister.Api.Tests` — source-recipient contribution and deduplication tests
- `ServiceCostCalculations.Api.Tests` — monthly cost-calculation document tests
- `FinancialReports.Api.Tests` — group rollups, transfers, article calculation, dynamics and quality-control tests
- `IncomeExpenses.Api.Tests` — income/expense document, outbox and ready form tests
- `Economist.slnx` — solution file
- `Client/` — Vue 3 + Vite web UI (subdivisions, income/expense articles and monthly records), using `@flaticon/flaticon-uicons` regular-rounded icons
- Dockerfiles live beside their owning projects (`Server/Authentication/Auth/Dockerfile`, `Server/Microservices/<Domain>/<Service>.Api/Dockerfile`, `Client/Dockerfile`); `docker-compose.yml` connects them with PostgreSQL, Redis and Kafka

## Authentication

The `Auth` server is a standalone OpenIddict authorization server:

- OIDC discovery is not exposed; endpoints are `/connect/authorize`, `/connect/token`,
  `/connect/userinfo`, `/connect/endsession`.
- Public client `economist-web` (authorization code flow with PKCE, refresh tokens).
- Confidential client `economist-service` uses client credentials for background
  service-to-service calls to protected internal APIs.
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
- Subdivision names are unique separately among groups and among element
  subdivisions (`(Name, IsFolder)`), so a group and an element may share the
  same displayed name while duplicates within either kind are rejected.
- An input document (`IncomeExpensesInput`) belongs to one subdivision, one
  calendar date and one document type (income or expense). Income and expense
  inputs are stored as separate documents owned by `IncomeExpenses.Api`.
- Input documents store the author and the last editor from the authenticated
  user. Register entries do not contain these audit fields.
- An input line stores an article ID, its name snapshot and amount. The current
  article type must match the document type when the input is saved; input
  documents and register entries do not store comments.
- Saving an input atomically stores the document and a transactional outbox
  message. The Kafka relay publishes the document snapshot, and the register
  microservice projects it into its own PostgreSQL database.
- Register entries keep the article type (income or expense) as it was when the
  operation was registered, so later catalog changes do not rewrite history.
- Every register entry also stores `IncomeExpenseKindId`: `1 — Собственные` or
  `2 — Косвенные`. Source documents write `1`, while service-cost calculation
  redistribution and its reversal write `2`.
  Integration messages without the field are treated as own, and the database
  migration fills existing entries with `1`. Unknown values are rejected and
  sent to the dead-letter topic.
- Every entry also stores `SourceSubdivisionId` and `SourceSubdivisionName`.
  For direct income, expense and fixed-expense allocations, the source is the
  posting subdivision. For an indirect transfer, a recipient line names the
  transferring subdivision, while the source subdivision’s reversal names
  itself. This makes each transfer step available in the register UI and API.
- Every register entry has an explicit source document type, document ID and
  human-readable document number.
  The UI distinguishes income inputs, expense inputs, and conditionally fixed
  expenses, and service cost calculations even when their numeric IDs are equal.
- The UI calls `IncomeExpenses.Api` directly through `/income-expenses-api`;
  the projected register is read directly from
  `Register.Api` through `/register-api/api/workspaces/income-expenses-register`.
- The UI edits input documents in a modal on the main income/expenses page. The
  read-only register, monthly totals and month/subdivision filters live on a
  separate page linked from the expenses menu group.
- Documents and register entries keep article and subdivision name snapshots,
  so later changes to the directories do not rewrite history. Existing input
  documents still require a current article of the matching type when saved again.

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
- `GET /organization-api/api/subdivision-characteristic-register?asOfDate=2026-12-25` returns the
  latest value effective on that date for every subdivision / characteristic
  pair. Without `asOfDate`, the endpoint returns the complete history.
- The UI at `/subdivision-characteristics` combines the characteristic
  directory, editable documents, and the register with an as-of-date view.

## Subdivision service provision

- `SubdivisionServiceProvisionDocument` records a monthly fact: one executor
  subdivision provided services to one or more recipient subdivisions.
- Documents, recipients, ID allocation and `ОУ` document numbers are owned by
  `ServiceProvision.Api` in the separate `service_provision` database.
- The UI calls the service directly through `/service-provision-api`.
- The service validates and resolves subdivisions through the internal
  Organization API and returns ready list and edit-form DTOs.
- The document stores the month, executor, distribution method, and recipients.
  It does not store service descriptions or amounts.
- Every document has a required distribution method. Available methods are
  stored in `ServiceProvisionDistributionMethods` and may be added only by
  database migrations. The available methods are
  `1 — Пропорционально доходам` and
  `2 — Пропорционально количеству оказанных услуг`.
- A subdivision cannot be both executor and recipient, and only one document
  per executor and month is allowed. This keeps later cost calculations
  unambiguous.
- The UI at `/subdivision-service-provision` lists documents by month and edits
  them in a compact modal form.
- Executor and recipient pickers show the five subdivisions used most recently
  and allow searching the complete directory by name.

## Actual service quantities

- `ActualServiceQuantityDocument` records a monthly source subdivision, one
  provided service, and one or more recipient subdivisions with fractional
  quantities rounded to four decimal places.
- A source cannot receive its own services and recipients cannot repeat inside
  one document. A source may have any number of documents in a month, even for
  the same service, but the same source–recipient pair may occur only once per
  calendar month across all documents. The service validates this rule and the
  database enforces it with a unique index.
- `ProvidedServices` is a hierarchical directory of groups and service items.
  Only service items can be selected in documents; moving groups excludes
  the moved group and its descendants as possible parents.
- Services used by documents cannot be deleted or converted into groups.
- Documents, the services directory, document numbering (`КУ`, document type
  `5`), and migrations are owned by `ActualServiceQuantities.Api` in the
  separate `actual_service_quantities` database.
- The UI calls the service directly through `/actual-service-quantities-api`.
  Its workspace endpoint returns the monthly list and current services catalog
  branch together; the independent form endpoint resolves subdivisions through
  the internal Organization API.
- The UI at `/actual-service-quantities` combines document and services tabs.
- Every create, update and delete of an actual quantity document adds a
  transactional outbox message. KafkaFlow publishes
  `economist.actual-service-quantities-register.v1` to
  `ActualServiceQuantitiesRegister.Api`.
- Existing documents without an outbox message are backfilled idempotently
  during service startup, so introducing the register does not require manual
  document re-saving.
- The separate `actual_service_quantities_register` database stores the full
  register entries by source subdivision, service and recipient subdivision.
  The consumer replaces the whole document projection on updates and removes it
  on deletions; duplicate and stale versions are ignored.
- The read-only UI at `/actual-service-quantities-register` calls the owning
  register service through `/actual-service-quantities-register-api`.

## Expense distribution register

- The new `ExpenseDistributionRegister.Api` owns the universal monthly register
  of source-recipient pairs between subdivisions.
- The public register rows contain only the period, source subdivision and
  recipient subdivision. Internal contribution rows remember which source
  documents produced each pair.
- Both `Оказание услуг подразделениям` and
  `Фактическое количество оказанных услуг` publish transactional outbox events
  to `economist.expense-distribution-register.v1`.
- A pair from different documents is stored once in the register. Deleting one
  contributing document keeps the pair while another document still confirms
  it; deleting the last contribution removes the row.
- Existing documents are backfilled idempotently on service startup.
- The read-only UI at `/expense-distribution-register` calls the owning service
  through `/expense-distribution-register-api`.

## Service cost calculations

- `ServiceCostCalculationDocument` is the monthly header document for service
  cost calculation and is unique per calendar month.
- New documents start with status `1 — Новый`. Statuses `2 — В обработке`
  and `3 — Обработан` are system-managed: the edit form shows the current
  status without allowing changes, and save/update commands do not accept a
  status value. The database enforces the `1..3` status range.
- Processing starts from the play action in the document list or edit form.
  The command atomically changes status to `2 — В обработке` and writes a
  `ServiceCostCalculationRequestedEvent` to the transactional outbox.
- Step 1 of processing reads the monthly pairs from
  `ExpenseDistributionRegister.Api` through its internal API using a
  service-to-service OAuth client-credentials token. It builds a directed
  acyclic graph with one or more roots. A node level is the longest path from
  any root, so every edge goes from a lower level to a higher one; cycles block
  processing with an explicit error.
- The hierarchy is stored in the dedicated
  `ExpenseDistributionHierarchyRegisterEntries` register inside the
  service-cost calculation database. Root nodes have level `1`, every edge
  records its parent and child levels, and reprocessing atomically replaces the
  previous hierarchy snapshot.
- Step 2 reads the raw monthly income/expense register through its authenticated
  internal API and walks the hierarchy starting at level `1`. For each
  subdivision it calculates `expenses - income`; a positive remainder is
  treated as uncovered cost.
- Uncovered cost is reversed on the source subdivision as a negative indirect
  expense and distributed to its child subdivisions as positive indirect
  expenses. The cascade proceeds level by level so child allocations are
  included in the next level’s calculation.
- The transfer method comes from the source subdivision’s service-provision
  document for the calculated month. Method `1` uses child income as weights.
  Method `2` sums the factual quantities of all services provided by the source
  to each direct child through the authenticated Actual Service Quantities
  internal API. If the source has no service-provision document, factual service
  quantities are used when they exist. With positive quantity weights, a child
  without provided services gets no share. If the selected method has no usable
  weights, the calculation falls back to child income and then to equal shares.
- Each source expense article is preserved, and rounding is performed in
  kopecks with a deterministic remainder.
- KafkaFlow publishes and consumes
  `economist.service-cost-calculations.commands.v1`. The processor calls the
  calculation service, writes the resulting register lines and the
  `3 — Обработан` status to its outbox and database in one transaction. A
  repeated start is blocked while status is already `2`.
- Each processing command records its execution stages in
  `ServiceCostCalculationExecutionStages`: preparation, hierarchy building,
  indirect-cost calculation and register result creation. Retries update the
  same stage with an incremented attempt count, while failure count and the last
  error remain available. The document edit popup exposes this history on the
  separate `Журнал расчёта` tab and refreshes it while processing is in progress.
- A processed document can be cancelled asynchronously from the undo action.
  Cancellation has its own KafkaFlow command consumer on
  `economist.service-cost-calculations.cancellations.v1` and its own processor.
  The processor publishes a register tombstone and returns the document to
  `1 — Новый` without invoking the calculation service. Duplicate cancellation
  commands are ignored.
- The document stores only its monthly header, status, audit fields, numbering
  and integration metadata. It does not store calculation lines or a snapshot
  of actual service quantities. Results are written only to the shared
  income/expense register.
- Reprocessing publishes a new register version that replaces the previous
  calculation result. A processed document must be cancelled before its month
  can be edited. Deleting a processed document publishes a tombstone that
  removes its result from the register.
- Documents and `РС` numbering are owned by `ServiceCostCalculations.Api` in a
  separate `service_cost_calculations` database. Document type code `6` is used.
- The service obtains monthly totals from the internal API of
  `ActualServiceQuantities.Api`, forwarding the authenticated user token, and
  returns ready list and form DTOs through `/service-cost-calculations-api`.
- The UI at `/service-cost-calculations` filters by calendar month and allows
  creating, viewing, processing, cancelling, reprocessing, and deleting the
  single monthly document. A processed document exposes an icon action that
  renders the stored hierarchy as a directed SVG graph, including multiple
  roots and explicit subdivision levels. Each node shows final monthly income,
  total expenses, own expenses and indirect expenses from the income/expense
  register. Links show the amount transferred by the current calculation
  document, and stroke width follows a square-root scale normalized to the
  largest transfer so medium amounts remain clearly distinguishable.
- Every graph node has an icon action that opens a read-only details popup. It
  breaks income and expenses down by article, shows own and indirect amounts,
  and explains the indirect-cost calculation: incoming transfers, available
  expenses, uncovered remainder, reversal, financial result and outgoing
  transfers by recipient.

## Financial reports

- `FinancialReports.Api` is a read-only microservice without a database. The
  UI calls its single public workspace endpoint through
  `/financial-reports-api/api/workspaces/financial-reports`; the browser does
  not gather data from other services.
- The report workspace is loaded for one calendar month in one request. The
  service calls the internal APIs of `Register.Api`, `Organization.Api`,
  `ActualServiceQuantities.Api`, `ServiceProvision.Api` and
  `ExpenseDistributionRegister.Api`, forwarding the current user token, and
  returns one ready-to-render DTO.
- `Register.Api` exposes an internal yearly register query so month-over-month
  dynamics and year-to-date results are calculated without twelve browser or
  service requests. Register rows also expose their operation date, source
  document number and document type for the detailed distribution report.
- The page at `/financial-reports` contains seven server-calculated tabs:
  financial result by subdivision and group; incoming/outgoing distribution;
  calculation by article; monthly dynamics; inter-subdivision transfers;
  actual services; and calculation-data quality control.
- Rows follow the subdivision hierarchy returned by the organization service.
  A group rolls up all descendant subdivisions, while system totals are summed
  from direct rows only, so group rows never cause double counting.
- `Expenses = own + indirect`; indirect reversals remain negative and reduce
  the total. `Financial result = income - expenses`, and profitability is
  calculated on the backend when income is positive.
- Transfers within one immediate organization group are marked separately
  from transfers between groups. Actual services and indirect transfers are
  aggregated by source, recipient and service/article on the backend.
- Quality control reports uncovered expenses without recipients, missing
  actual services for the selected distribution method, actual services
  without a service-provision document, distribution links without register
  transfers, incomplete hierarchy levels, missing hierarchy nodes and missing
  effective subdivision characteristics.

## Conditionally fixed expenses

- A `ConditionallyFixedExpenseDocument` stores an operation date, one expense
  article, an allocation basis characteristic, a total amount, and one or more
  recipient subdivisions.
- On save, the service takes each subdivision's latest characteristic value
  effective on the document date and distributes the total proportionally.
  Amounts are rounded to kopecks with the remainder assigned deterministically
  so their sum always equals the document total.
- Documents and allocations are owned by `FixedExpenses.Api` in the separate
  `fixed_expenses` PostgreSQL database. `FixedExpenses.Api` resolves and validates
  the expense article through the internal Articles API. The UI calls this
  microservice directly through `/fixed-expenses-api`.
- The microservice resolves organization characteristics through the internal
  organization API using the forwarded user token. It snapshots the article,
  characteristic and subdivision names used in the allocation.
- The monthly list endpoint returns a separate lightweight summary DTO with
  subdivision count and names. Full allocations are loaded only by the
  independent `GetById` endpoint when the edit popup opens.
- The fixed-expense list workspace returns only prepared document rows; it
  does not include organization or article directories. `FixedExpenses.Api`
  calls Organization and Articles internal APIs when opening the form and
  returns a self-contained create/edit contract.
- Each allocation is published as an expense register line in the same
  document snapshot through the microservice's transactional outbox and
  KafkaFlow producer.
- Editing or deleting the document emits a new snapshot or tombstone event;
  the register consumer replaces or removes all projection lines for that
  source document atomically.
- Legacy fixed-expense tables and code remain in the main database for
  rollback compatibility; active UI workflows use `FixedExpenses.Api` directly.

## Kafka and transactional outbox

- The income/expense register uses
  `economist.income-expenses-register.v1`. Its message key is the stable source
  key (`income-expenses-input:{id}`,
  `conditionally-fixed-expense:{id}`, or `service-cost-calculation:{id}`), so
  all changes for one document preserve their Kafka order.
- `RegisterDocumentChangedEvent` carries an event ID, source type, unsigned
  document ID and number, a monotonic version, a deletion flag, operation date
  and a complete list of register lines. A deleted document is represented by
  a tombstone event.
- Document services never write to the register database. They insert the
  document change and an `OutboxMessages` row in one PostgreSQL transaction.
- Kafka access goes through KafkaFlow 4.2 (`KafkaFlow`, Microsoft DI, hosting
  and logging adapters) while KafkaFlow itself continues to use
  `Confluent.Kafka 2.8.0` and the native `librdkafka` client.
- `Economist.Outbox` owns the shared `OutboxMessage` entity and generic
  `OutboxRelay<TDbContext>`. Each service supplies only its DbContext, Kafka
  producer name and producer registration.
- KafkaFlow manages producer and consumer lifecycles. `OutboxRelay` publishes
  pending rows with an idempotent KafkaFlow producer configured for
  `acks=all`, and marks a row processed only after Kafka confirms persistence.
  A crash or failed database update can cause a duplicate publish; it cannot
  lose an event.
- The register consumer is a KafkaFlow middleware pipeline with
  `JsonCoreDeserializer` and the typed
  `RegisterProjectionHandler : IMessageHandler<RegisterDocumentChangedEvent>`.
  The handler keeps processing the message until the projection transaction
  commits; KafkaFlow completes the message and stores its offset only after
  the handler pipeline returns. Duplicate and stale events are ignored using
  the per-document `LastVersion` stored in `RegisterProjectionStates`.
- An outer KafkaFlow middleware handles deserialization failures and moves
  invalid raw payloads to the dead-letter topic before the message can be
  completed.
- Malformed or invalid events are moved to
  `economist.income-expenses-register.v1.dlq` through a KafkaFlow producer;
  the source message is completed only after the dead-letter record is
  persisted.
- The full actual-service register uses
  `economist.actual-service-quantities-register.v1` and
  `ActualServiceQuantityRegisterChangedEvent`. Its consumer has the same
  versioned replace/tombstone semantics and a dedicated dead-letter topic
  `economist.actual-service-quantities-register.v1.dlq`.
- The expense-distribution register uses
  `economist.expense-distribution-register.v1`. It accepts contribution events
  from multiple document types and materializes unique monthly pairs.
- `IncomeExpenses.Api`, `FixedExpenses.Api`,
  `ServiceCostCalculations.Api`, `ActualServiceQuantities.Api`, and
  `ServiceProvision.Api` own transactional outboxes in their respective
  databases.
- The UI reads the register from `Register.Api` through `/register-api`.
  `Register.Api` calls the internal Organization API and returns the complete
  screen DTO with entries and subdivision options.
- `ActualServiceQuantitiesRegister.Api` owns the complete actual-service
  register and returns its ready monthly workspace directly.

## Document identifiers

- All document primary keys and document references use 64-bit unsigned
  `ulong` values, stored as PostgreSQL `numeric(20,0)`.
- The upper 10 bits (`63..54`) store `DocumentType`; bits `53..0` store the
  local document number. All 1024 type codes are available because document
  IDs are treated as a bit field rather than a positive sequential number.
- `Economist.Documents` owns one `DocumentType` enum with system-wide codes:
  `1` income/expense input, `2` conditionally fixed expense, `3` subdivision
  characteristic, `4` service provision, `5` actual service quantity, and `6`
  service cost calculation.
  Every service reuses this enum and the shared `DocumentIdCodec` for
  composing and parsing IDs.
- `DocumentIdService` allocates local sequence values, while `DocumentIdCodec`
  composes and parses the encoded IDs. Counters are persisted per document type
  in `DocumentIdSequences`.
- `DocumentNumberService` assigns a human-readable number consisting of a
  two-letter Russian prefix and a six-digit sequence: `ВД`, `ВР`, `УП`, `ХР`, or
  `ОУ`, `КУ`, `РС`. Counters are stored per calendar year and prefix, reset on January 1,
  and issued numbers are uniquely registered in `DocumentNumberRegistries`.
- 64-bit document IDs are serialized as JSON strings so browsers do not lose
  precision after parsing JavaScript numbers.

## Docker

```bash
docker build -t economist-auth:dev -f Server/Authentication/Auth/Dockerfile .
docker build -t economist-organization:dev -f Server/Microservices/Organization/Organization.Api/Dockerfile .
docker build -t economist-articles:dev -f Server/Microservices/Articles/Articles.Api/Dockerfile .
docker build -t economist-user-settings:dev -f Server/Microservices/UserSettings/UserSettings.Api/Dockerfile .
docker build -t economist-fixed-expenses:dev -f Server/Microservices/FixedExpenses/FixedExpenses.Api/Dockerfile .
docker build -t economist-income-expenses:dev -f Server/Microservices/IncomeExpenses/IncomeExpenses.Api/Dockerfile .
docker build -t economist-register:dev -f Server/Microservices/Register/Register.Api/Dockerfile .
docker build -t economist-service-provision:dev -f Server/Microservices/ServiceProvision/ServiceProvision.Api/Dockerfile .
docker build -t economist-actual-service-quantities:dev -f Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api/Dockerfile .
docker build -t economist-actual-service-quantities-register:dev -f Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api/Dockerfile .
docker build -t economist-expense-distribution-register:dev -f Server/Microservices/ExpenseDistributionRegister/ExpenseDistributionRegister.Api/Dockerfile .
docker build -t economist-service-cost-calculations:dev -f Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api/Dockerfile .
docker build -t economist-financial-reports:dev -f Server/Microservices/FinancialReports/FinancialReports.Api/Dockerfile .
docker build -t economist-client:dev -f Client/Dockerfile Client
docker compose up -d --no-build
```

- Organization API: http://localhost:8082
- Register API: http://localhost:8083
- Fixed expenses API: http://localhost:8084
- Articles API: http://localhost:8085
- User settings API: http://localhost:8086
- Service provision API: http://localhost:8087
- Income expenses API: http://localhost:8088
- Actual service quantities API: http://localhost:8089
- Service cost calculations API: http://localhost:8091
- Financial reports API: http://localhost:8094
- Kafka external bootstrap server: `localhost:9094`
- Register database: `localhost:5435`
- Fixed expenses database: `localhost:5436`
- Articles database: `localhost:5437`
- User settings database: `localhost:5438`
- Service provision database: `localhost:5439`
- Income expenses database: `localhost:5440`
- Actual service quantities database: `localhost:5441`
- Service cost calculations database: `localhost:5442`
- Auth: http://localhost:8090
- UI: http://localhost:8081 (nginx serves the SPA and proxies Auth and all microservice prefixes)

## Run locally

```bash
# Auth server (http://localhost:5034)
cd Server/Authentication/Auth && dotnet run

# Organization microservice (http://localhost:5035)
cd Server/Microservices/Organization/Organization.Api && dotnet run

# Articles microservice (http://localhost:5038)
cd Server/Microservices/Articles/Articles.Api && dotnet run

# User settings microservice (http://localhost:5039)
cd Server/Microservices/UserSettings/UserSettings.Api && dotnet run

# Service provision microservice (http://localhost:5040)
cd Server/Microservices/ServiceProvision/ServiceProvision.Api && dotnet run

# Income expenses microservice (http://localhost:5041)
cd Server/Microservices/IncomeExpenses/IncomeExpenses.Api && dotnet run

# Register microservice (http://localhost:5036)
cd Server/Microservices/Register/Register.Api && dotnet run

# Fixed expenses microservice (http://localhost:5037)
cd Server/Microservices/FixedExpenses/FixedExpenses.Api && dotnet run

# Actual service quantities microservice (http://localhost:5042)
cd Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api && dotnet run

# Actual service quantities register microservice (http://localhost:5044)
cd Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api && dotnet run

# Expense distribution register microservice (http://localhost:5045)
cd Server/Microservices/ExpenseDistributionRegister/ExpenseDistributionRegister.Api && dotnet run

# Service cost calculations microservice (http://localhost:5043)
cd Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api && dotnet run

# Financial reports microservice (http://localhost:5046)
cd Server/Microservices/FinancialReports/FinancialReports.Api && dotnet run

# Client (http://localhost:5173)
cd Client && npm install && npm run dev
```

Kafka and the transactional outbox are enabled by the Compose environment. For a
local Kafka-backed register, start Kafka on `localhost:9094` and set
`Kafka__Enabled=true` for `IncomeExpenses.Api`, `FixedExpenses.Api` and `Register.Api`.

The Vite dev server also checks `/api/account/me` before serving the UI and
proxies each frontend API prefix to its owning service.

## Organization microservice

- The organization service owns subdivisions, characteristics, characteristic documents and the characteristic register in a separate `organizations` PostgreSQL database.
- The web client calls it through `/organization-api`, which nginx and Vite proxy to the organization service with the user's JWT.
- Owning microservices resolve subdivisions, characteristics and characteristic values through the internal Organization API and forward the current user's authorization header.
- Documents keep subdivision and characteristic identifiers plus name snapshots, but no database foreign keys cross the service boundary.
- Legacy organization tables and application services remain in the shared legacy database/codebase for rollback compatibility; no standalone legacy API host runs.

## Articles microservice

- `Articles.Api` owns the `IncomeExpensesItems` hierarchy in the separate
  `articles` PostgreSQL database. The internal CRUD API is available at
  `/api/income-expenses-items`.
- The UI calls `Articles.Api` directly through `/articles-api`.
  `IncomeExpenses.Api` and `FixedExpenses.Api` also use its internal API when their documents need
  current article names and validation.
- Article reads use the shared Redis instance with a 10-minute TTL. Keys are
  versioned as `articles:{version}:{query}` below the shared `economist:` prefix.
- Every create, update or delete rotates `articles:cache:version`. Existing
  namespaces immediately become unreachable; reads repopulate the new namespace
  from PostgreSQL. If Redis is unavailable, article reads fall back to PostgreSQL.
- Income/expense inputs, fixed-expense documents and register entries keep
  snapshot data, so no database foreign keys cross the service boundary. The
  legacy article table remains in the main database for rollback compatibility.

## User settings microservice

- `UserSettings.Api` owns per-user key/value settings in the separate
  `user_settings` PostgreSQL database.
- The service identifies the user from the validated JWT and exposes internal
  CRUD endpoints under `/api/user-settings`. Clients cannot select another
  user's settings through request parameters.
- The UI calls the service directly through `/user-settings-api/api/user-settings`.
- Settings remain isolated by user; values are JSON, capped at 100 KB, and
  keyed by a trimmed string up to 200 characters.
- The legacy `UserSettings` table remains in the main database for rollback
  compatibility.

## BFF and UI screen contracts

- The BFF boundary belongs to the microservice that owns the entity shown by a
  page or form. There is no central facade API.
- The web client calls the public API of that owning microservice. Nginx and
  Vite expose dedicated prefixes such as `/organization-api`,
  `/articles-api`, `/fixed-expenses-api`, `/register-api` and
  `/service-provision-api`, `/income-expenses-api` and `/user-settings-api`.
  The actual-service document and directory use `/actual-service-quantities-api`.
  The complete actual-service register uses
  `/actual-service-quantities-register-api`.
  The expense-distribution register uses `/expense-distribution-register-api`.
  Service cost calculations use `/service-cost-calculations-api`.
  Financial reports use `/financial-reports-api`.
- Each screen uses one ready workspace DTO from its owning service. The browser
  does not call internal service APIs or merge reference data from multiple
  services.
- When the owning service needs data from another microservice, its backend
  calls that service's internal API with the forwarded user JWT, combines the
  data, and returns one complete DTO to the web client.
- `Organization.Api` owns hierarchy, characteristics, their documents and form
  contracts. `Articles.Api` owns the article hierarchy workspace.
- `FixedExpenses.Api` owns fixed-expense commands and ready list/form contracts,
  resolving organizations and articles internally.
- `Register.Api` owns register queries and aggregates subdivision options from
  the internal Organization API.
- `ServiceProvision.Api` owns service-provision documents and resolves subdivision
  options through the internal Organization API.
- `ActualServiceQuantities.Api` owns the services hierarchy and actual quantity
  documents and resolves subdivisions through the internal Organization API.
- `ActualServiceQuantitiesRegister.Api` owns the full actual-service register
  read model and consumes document changes asynchronously.
- `ExpenseDistributionRegister.Api` owns the deduplicated source-recipient
  register and consumes contributions from multiple document types.
- `ServiceCostCalculations.Api` owns monthly calculation documents and obtains
  monthly totals from the internal Actual Service Quantities API.
- `FinancialReports.Api` owns the read-only report workspace and combines the
  income/expense register, organization hierarchy, actual services and
  distribution metadata on the backend.
- `IncomeExpenses.Api` owns input documents, lines, `ВД`/`ВР` numbering and its
  outbox. It calls Organization and Articles internally for validation and ready
  screen DTOs.
- Save, update and delete operations remain explicit commands to the owning
  service; document list workspaces remain lightweight and edit forms use
  dedicated self-contained endpoints.
- Document lists support backend sorting with `sortDirection` values
  `Ascending` and `Descending`. Lists whose documents have one subdivision
  accept `Number`, `Date` and `Subdivision`; documents that can contain several
  subdivisions accept only `Number` and `Date`. The default is date descending,
  and the frontend triggers sorting by clicking the corresponding table header.
  A repeated click toggles the direction; the browser only sends the selected
  parameters and renders the returned order.
- Register tables use the same backend-driven sortable headers. The income and
  expense register supports date, posting subdivision and source subdivision;
  the factual-services and expense-distribution registers support source and
  recipient subdivisions; the characteristic register supports effective date
  and subdivision.
- Document lists and registers accept an inclusive exact-date range through
  `from` and `to` (`yyyy-MM-dd`) and return the resolved `periodFrom`/
  `periodTo`. Date-based entries are filtered by their operation date; monthly
  documents and entries are included when their calendar month intersects the
  selected range. When the period is omitted, the workspace selects the latest
  period with available data. Single-month workspaces remain backward
  compatible through `year`/`month`.

## Organization cache

- A shared Redis container is available to the services for distributed caching.
- `Organization.Api` caches subdivision reads, characteristic reads, characteristic documents and characteristic register queries for 10 minutes.
- Cache keys are versioned with `organization:cache:version`. Every subdivision, characteristic, characteristic document or register mutation writes a new version, so subsequent reads immediately use a fresh namespace.
- Readers that started before a mutation may only populate the previous versioned namespace. Those entries are no longer selected and expire by TTL.
- If Redis is temporarily unavailable, organization reads fall back to PostgreSQL and continue working without cache.

## Tests

Для повторной очистки прикладных баз и загрузки согласованного тестового
набора используется скрипт:

```bash
node scripts/seed-test-data.mjs
```

Скрипт останавливает прикладные сервисы, пересоздаёт схемы баз данных
микросервисов, очищает Redis и темы Kafka, запускает сервисы и применяет
миграции. База Auth с demo-пользователями сохраняется. Затем создаются
10 корневых групп и 100 статей, 10 корневых групп и 70 подразделений,
характеристики подразделений, документы доходов/расходов, оказания услуг,
фактических услуг и условно-постоянных расходов за октябрь–декабрь 2027 года,
а также три обработанных документа «Расчёт стоимости услуг».

Каждый запуск получает новый случайный seed и печатает команду для его
повторения. Суммы документов, количество строк, наборы статей, подразделения-
участники, способы распределения, характеристики и объёмы услуг варьируются
по месяцам и подразделениям. Для воспроизводимого набора:

```bash
node scripts/seed-test-data.mjs --seed=4017916492
```

Проверить только справочники без изменения данных:

```bash
node scripts/seed-test-data.mjs --validate-only
```

```bash
dotnet test Server/Economist.slnx
```
