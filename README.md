# DamageAssessmentSrv

## Overview
DamageAssessmentSrv is an ASP.NET Core Web API for
processing insurance damage assessment requests.

## Technology Stack
- .NET 10 / ASP.NET Core
- Entity Framework Core
- PostgreSQL
- Docker

## NuGet Packages and Dependencies

The DamageAssesmentSrv project uses NuGet packages to provide
database connectivity, object-relational mapping, container
development support, API documentation, and database migration
tooling.

### Main Dependencies

**Microsoft.EntityFrameworkCore (10.0.16)**
Provides the object-relational mapping (ORM) framework used to
manage database entities, queries, and persistence operations.

**Microsoft.EntityFrameworkCore.Relational (10.0.16)**
Provides relational database functionality, including SQL
query generation, transactions, entity relationships, and
database schema management.

**Microsoft.EntityFrameworkCore.Design (10.0.16)**
Provides design-time services required for creating and
managing Entity Framework Core database migrations.

**Npgsql (10.0.0)**
Provides the .NET database driver used to establish connections
and communicate with PostgreSQL.

**Npgsql.EntityFrameworkCore.PostgreSQL (10.0.0)**
Integrates PostgreSQL with Entity Framework Core, allowing
database operations through LINQ queries and EF Core mappings.

**Swashbuckle.AspNetCore (10.3.1)**
Provides Swagger/OpenAPI documentation and an interactive
interface for exploring and testing API endpoints.

**Microsoft.VisualStudio.Azure.Containers.Tools.Targets
(1.24.2-preview.1)**
Provides container build and debugging integration within
Visual Studio, supporting Docker-based development.

### Transitive Dependencies

NuGet automatically resolves additional packages required
by the main dependencies.

These include:
- Microsoft.CodeAnalysis components for Roslyn compiler
  services and design-time
  
## Current Development Status
The initial project structure has been created.

The project currently contains:
- Domain models
- Assessment request contract
- Assessment requests controller
- Entity Framework Core DbContext
- Reference data service
- API key and request validators
- Dockerfile
- The Solution contains currently the API Key as hardcoded values in the AppDbContext
- The values will be moved later in a configuration file.
- Document upload functionality implemented
- HTTP POST endpoint for adding documents to claims
- Implemented ClaimHistoryService for creating historical snapshots of damage claims.
- Added tracking of claim status, routing decisions, version, and associated document types.
- Integrated claim history snapshots with Entity Framework Core change tracking.
- Added UTC timestamps and action identifiers for audit traceability.
- Successfully applied the Claim History migration  to the PostgreSQL database.
  
### Webhook Outbox (Experimental)

- Initial concept for webhook event handling using the Outbox Pattern.
- Proposed separation of webhook event persistence and HTTP delivery.
- Intended to support asynchronous processing and retry mechanisms.
- The implementation has not been tested or validated.
- Further development and integration testing are required.
- Not production-ready.

**Status:** Experimental concept only. No functional testing has been performed.

## Database Migrations
The database schema is intended to be managed through
versioned Entity Framework Core migrations rather than
manual SQL schema creation.

The database schema is managed through versioned
Entity Framework Core migrations rather than manual
SQL scripts.

### Prerequisites

- PostgreSQL must be running.
- The database connection string must be configured.
- The EF Core CLI tools must be installed.
- Add nuget package Microsoft.EntityFrameworkCore.Design
### Creating the Initial Migration

Run the following command from the API project directory:

```powershell
dotnet ef migrations add InitialCreate
```

### Add  migration for Assessment Routing 

The assessment routing functionality determines how
insurance damage claims are routed based on business rules.

Supported routing conditions:
- Threshold: Evaluates claims against configured thresholds.
- AlwaysExpert: Routes claims for expert assessment.
- MissingDocuments: Handles claims with missing required documents.

Routing logic is implemented in the RoutingService.

```powershell
dotnet ef migrations add AddAssessmentRouting
```

### Password in environment variable
The database password is not anymore available in the code
Please use rename the ./.env_template to ./.env and update the password

### Claim Documents

The API supports adding documents to existing damage claims.

#### Add Documents (HTTP POST)

The AddDocuments endpoint allows clients to submit
documents associated with an existing damage claim.

This functionality extends the claim management workflow
by supporting document submission after claim creation.

#### API Endpoint

Method: POST

Route: {externalOrderId}/documents

Request:
- Claim identifier
- Document information

Response:
- Success response
- Validation errors
- Claim not found, if applicable

## Claim History

### Overview

The Claim History feature provides historical snapshots
of damage claims to support traceability and auditing.

The implementation uses ClaimHistoryService to capture
the state of a DamageClaim at specific points in its
lifecycle.

### Implementation

ClaimHistoryService is located in the Services layer
and uses AppDbContext for database persistence.

The service exposes the following method:

SaveSnapshot(DamageClaim claim, string action)

When invoked, the method creates a ClaimHistory record
containing the current claim state.

### Snapshot Data

Each snapshot captures:

- ClaimId
- CorporationId
- ExternalOrderId
- CountryId
- DamageTypeId
- EstimatedDamageAmount
- IncidentDate
- IsEmergency
- Route
- Status
- RoutingReason
- Version
- Action
- CreatedAtUtc
- ClaimUpdatedAtUtc

### Claim History Database Migration

- Created an Entity Framework Core migration to introduce
  claim history persistence in PostgreSQL.
- Added the ClaimHistory and ClaimDocumentHistory entities
  to support historical snapshots of damage claims.
- Configured the relationship between claim history records
  and their associated document history entries.
- Integrated the history entities into the EF Core
  database model.
- Database schema changes are managed through versioned
  EF Core migrations.

### Webhook Outbox (Experimental / Proof of Concept)

- Introduced an initial concept for webhook event handling
  using the Outbox Pattern.
- The proposed architecture separates webhook event
  persistence from external HTTP delivery.
- Intended to support asynchronous webhook processing
  and future retry mechanisms.
- The implementation is currently experimental and
  has not been tested or validated.
- No guarantees are provided regarding event delivery,
  reliability, or production readiness.
- Further implementation, integration testing, and
  validation are required.

**Status:** Concept only / Not tested / Not production-ready.

### Add  migration for Webhook 

- Introduced the CorporateWebhook EF Core migration
  as part of the experimental webhook implementation.
- The webhook functionality remains experimental
  and has not been functionally tested.
- Migration execution and database integration
  require verification.
  
  ## Testing

The project uses NUnit for automated testing,
targeting .NET 10.

### Test Project Setup

The test project was initially created using:

```powershell
dotnet new nunit -n DamageAssessmentApi.Tests -f net10.0
```

The test project can be added to the solution using:

```powershell
dotnet sln add .\DamageAssessmentApi.Tests\DamageAssessmentApi.Tests.csproj
```

### Running Tests

Run the tests from the solution root:

```powershell
dotnet test .\DamageAssessmentApi.Tests\DamageAssessmentApi.Tests.csproj
dotnet sln add .\DamageAssessmentApi.Tests\DamageAssessmentApi.Tests.csproj
dotnet add .\DamageAssessmentApi.Tests\DamageAssessmentApi.Tests.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.1
dotnet test .\DamageAssessmentApi.Tests.csproj --logger "console;verbosity=detailed"
```

### Current Test Coverage

Initial tests focus on RoutingService, including:

- Threshold-based routing
- AlwaysExpert routing
- MissingDocuments handling

Additional tests and integration testing are planned.

### Current Test Results

The initial NUnit test suite has been executed
successfully on .NET 10.

Test results:
- Total tests: 5
- Passed: 5
- Failed: 0
- Skipped: 0

Validated routing scenarios:
- Emergency claims routed to expert review.
- Fire damage routed to expert review.
- Missing documents routed to manual review.
- Threshold exceeded routed to expert review.

All currently implemented tests passed.


## OpenAPI Documentation

The API provides an automatically generated OpenAPI
specification based on the implemented endpoints
and request/response contracts.

### Accessing the Documentation

When running in the Development environment:

- OpenAPI JSON: /openapi/v1.json
- Swagger UI: /swagger

### Exported Specification

A generated snapshot of the API specification
can be stored in:

docs/openapi.json

The document should be regenerated whenever
API endpoints or contracts change.