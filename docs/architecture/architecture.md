# RobotStore Architecture

## Status

This document describes the agreed starting architecture, not an implemented or deployed system. The starting point represents an existing enterprise application undergoing incremental modernization: Ordering has already been extracted from the monolith into an independently deployable API, while the relational persistence layer remains shared for the remaining monolith capabilities. Ordering has since been given its own database (see [ADR 0001](adr/0001-separate-order-database.md)).

This is the baseline architecture, not a prescribed target architecture. Details will evolve as requirements are established and the application is built.

## Architectural Approach

Evolve the existing architecture incrementally in response to business and technical requirements, including independent scalability, reuse of business capabilities across applications, and maintainability. Consider the business cost and risk of architectural change as well as implementation and operational costs.

Preserve meaningful domain boundaries without introducing infrastructure, distribution, or abstractions that are not justified by current requirements. Existing architectural compromises are part of the starting state and should not be removed without an explicit decision.

## System Overview

```mermaid
flowchart TD
    CustomerUI[Customer UI - eCommerce and Portal] --> BFF[Backend for Frontend]
    BFF --> API[RobotStore.Api - Monolith]
    BFF --> Order[RobotStore.Order.Api]
    InternalUI[Internal UI - Product and Photo Management] --> API
    API --> DB[(Azure SQL Database)]
    Order --> OrderDB[(Azure SQL Database - Orders)]
    InternalUI --- Blob[(Azure Blob Storage - Product Photos)]
    Blob --- Photo[Product Photo Processing Function]
    Generator[Robot Event Generator - Azure Function] --> Table[(Azure Table Storage)]
    EventAPI[Robot Event API] --> Table
    Poller[Robot Event Poller] --> EventAPI
    Poller --> DB
```

The customer-facing and internal UIs are separate React and Vue applications, respectively. The customer UI accesses backend capabilities through a Backend for Frontend (BFF). The internal UI supports product and photo management.

The monolith and Order API are independently deployable ASP.NET Core applications. The monolith retains the Account, Customer, Product Catalog, and Inventory capabilities. Ordering is a separate service with its own Azure SQL database, EF Core context, and migrations.

Azure Functions support product photo processing and robot event polling. The Robot Event API and Event Generator represent an external monitoring system and are implemented separately from the RobotStore business applications. The generator produces events stored in Azure Table Storage; the poller retrieves events through the Robot Event API and writes them directly to Azure SQL for consumption by the customer portal through the application backend.

The diagram shows major components and data flows, not a complete specification of API calls, authentication, or processing workflows.

## Business Capabilities

| Capability | Initial responsibility | Hosting boundary |
| --- | --- | --- |
| Ordering | Order creation, order lifecycle, and order history | Order API |
| Inventory | Inventory availability and stock management | Monolith |
| Product Catalog | Product information and catalog management | Monolith |
| Customer | Customer information | Monolith |
| Account | Customer account management | Monolith |
| Robot Monitoring | Ingestion and availability of robot event data for customer consumption | Poller and monolith |

These are initial responsibility boundaries, not a complete specification of business behavior. Detailed workflows, authentication, payment processing, and other requirements remain to be defined.

## Application and Service Boundaries

- Organize the monolith by business capability using namespaces within the API project.
- Keep Ordering independently buildable and deployable from the monolith.
- Use explicit interfaces for in-process business operations and explicit HTTP contracts for communication between independently deployed services where required.
- Define observable service behavior, including filtering semantics, side effects, and failure conditions. Consumers must not rely on undocumented implementation behavior.
- Avoid circular dependencies and unnecessary duplication of business logic. Keep business logic independent of HTTP transport and frontend presentation.
- The Order API owns its own database. Other capabilities remain on the monolith's shared persistence layer until separately decided.

## Persistence

Use Entity Framework Core. The monolith uses its own Azure SQL database and DbContext; the Order API uses a separate Azure SQL database with its own DbContext and migrations. Use separate databases for development and production.

The Order API owns the order data and schema; other services must not read or write it directly and must use the Order API's HTTP contract. Within the monolith, capabilities continue to share one database and context. Cross-service references (for example, order items referencing product IDs) are plain identifiers without database foreign keys.

The Robot Event Poller writes directly to the relational database as part of the current ingestion data flow. The external robot monitoring system uses Azure Table Storage independently of the relational application database. Product photos are stored in Azure Blob Storage.

Determine transaction boundaries and consistency requirements from actual business workflows. Separate databases mean operations across service processes are not atomic. Consider concurrency, partial failures, retries, idempotency, and recovery where relevant. Do not introduce distributed transaction or messaging infrastructure speculatively.

## Deployment and Infrastructure

- Frontends: Azure Static Web Apps.
- ASP.NET Core APIs and BFF: Azure App Service.
- Background processing: Azure Functions.
- Relational database: Azure SQL Database.
- Additional storage: Azure Blob Storage and Azure Table Storage.
- Source control: GitHub monorepo containing applications, services, external-system simulators, tests, and infrastructure definitions.
- CI/CD: independent GitHub Actions workflows under `.github/workflows/`, with path filters that account for shared dependencies.
- Infrastructure definitions and deployment support files: `infrastructure/`.
- Prefer Entra ID and managed identity for Azure resource access where supported. Keep credentials out of source control.

The Robot Event API and Event Generator are Python applications. The Event Generator is hosted as an Azure Function. Hosting details for the Robot Event API remain to be determined.

The initial architecture does not require Docker, Kubernetes, Terraform, a message broker, distributed caching, or a dedicated API gateway. These may be introduced when requirements justify them.

## Testing and Testability

Maintain component-level unit and integration tests and a system-level automated test suite covering business workflows across application boundaries. Design business-critical workflows to support deterministic testing of relevant failure conditions, including partial failures, concurrency, duplicate requests, and recovery.

System tests should verify business invariants and observable behavior rather than incidental implementation details, so that they remain useful as the architecture evolves. Capture known scenarios as explicitly unimplemented test cases where necessary.

## Architectural Evolution

Potential future changes include extracting additional business capabilities from the monolith, separating persistence ownership, independently scaling services, and introducing asynchronous communication. These are possible architectural evolutions, not instructions to implement them in advance.

Repository separation is not a prerequisite for independent deployment. Evaluate architectural changes against business requirements, operational costs, and the existing system's behavior. Preserve business invariants through each transformation.

Record significant architectural decisions in `docs/architecture/adr/`, including context, alternatives, the decision, and consequences. Update this document to reflect the current architecture rather than retaining obsolete implementation guidance or presenting proposed changes as implemented decisions.

## Controllers, Repositories, and Domain Logic

### Repositories

- Repositories are specific to domain entities or aggregates (e.g., `CustomerRepository`, `OrderRepository`).
- Repositories encapsulate persistence, query construction, and interaction with the underlying data store.

### Controllers

- Controllers call repositories directly for read operations. Do not introduce an intermediate service layer for data retrieval.
- Controllers may orchestrate straightforward write operations using domain entities and repositories.
- Controllers are responsible for HTTP concerns and lightweight orchestration, not business logic.

### Domain Logic and Services

- Business rules and invariants should reside within domain entities wherever practical.
- Do not introduce pass-through services that merely delegate calls to repositories.

Additional abstractions must be justified by actual complexity or demonstrated need, not anticipated future requirements.