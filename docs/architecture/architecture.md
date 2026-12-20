# RobotStore Architecture

## Status

This document describes the current architecture of RobotStore, reflecting an enterprise application undergoing incremental development and modernization. Ordering has been extracted from the monolith into an independently deployable API with its own database (see [ADR 0001](adr/0001-separate-order-database.md)). The remaining monolith capabilities continue to share a relational persistence layer.

The architecture is evolutionary rather than a prescribed target state. It will continue to adapt as business requirements, operational demands, and system capabilities evolve.

## Architectural Philosophy

Apply domain-driven design principles where they provide demonstrable value. Favor simple implementations that can evolve over more sophisticated implementations that anticipate complexity.

Abstractions and architectural layers must represent meaningful responsibilities, encapsulate complexity, or establish necessary boundaries.

The objective is not to minimize abstraction, but to eliminate abstraction and indirection that serve no meaningful purpose.

Do not introduce intermediate layers solely to satisfy a conventional architectural pattern, maintain structural symmetry, or accommodate hypothetical future requirements.

Introduce new abstractions when a distinct responsibility or boundary emerges. Architectural consistency is achieved through consistent application of these principles, not through uniformity of class structure.

## Architectural Approach

Evolve the existing architecture incrementally in response to business and technical requirements, including independent scalability, reuse of business capabilities across applications, and maintainability. Consider the business cost and risk of architectural change as well as implementation and operational costs.

Preserve meaningful domain boundaries without introducing infrastructure, distribution, or abstractions that are not justified by current requirements. Existing architectural compromises are part of the starting state and should not be removed without an explicit decision.

## System Overview

```mermaid
flowchart TD
    subgraph Commerce["Customer Application"]
        CustomerUI["Customer UI - eCommerce and Portal"]
        API["RobotStore.Api - API Gateway / Monolith"]
        Order["RobotStore.Order.Api"]
        OrderDB[("Azure SQL Database - Orders")]

        CustomerUI --> API
        API --> Order
        Order -->|Product lookup| API
        Order --> OrderDB
    end

    subgraph Management["Internal Management"]
        InternalUI["Internal UI - Product and Photo Management"]
        InternalAPI["Internal Management API"]
        Blob[("Azure Blob Storage - Product Photos")]
        Photo["Product Photo Processing Function"]

        InternalUI --> InternalAPI
        InternalUI --- Blob
        Blob --- Photo
    end

    subgraph Events["Robot Event Ingestion"]
        Poller["Robot Event Poller"]
        EventAPI["Robot Event API"]
        Generator["Robot Event Generator - Azure Function"]
        Table[("Azure Table Storage")]

        Poller --> EventAPI
        EventAPI --> Table
        Generator --> Table
    end

    DB[("Azure SQL Database - Monolith")]

    API --> DB
    InternalAPI --> DB
    Poller --> DB

    style InternalAPI stroke-dasharray: 5 5
```

The customer-facing and internal UIs are separate React and Vue applications, respectively. The customer UI accesses backend capabilities through an API Gateway. The internal UI supports product and photo management.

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

## API Security

- Both APIs authenticate callers with Microsoft Entra ID bearer tokens and require the `Api.Access` app role on all endpoints by default. Anonymous endpoints are opted in explicitly. Currently only the product catalog is anonymous, and it is rate limited. See [ADR 0003](adr/0003-entra-id-api-authentication.md).
- Service-to-service HTTP calls authenticate with the calling App Service's managed identity.
- Customer authentication and account management are not yet defined.

## Application Architecture

### Repositories

- Repositories are specific to domain entities or aggregates (e.g., `CustomerRepository`, `OrderRepository`).
- Repositories encapsulate persistence, query construction, and interaction with the underlying data store.
- Repositories encapsulate persistence operations and queries that have meaningful domain or application responsibilities.
- Persistence of domain aggregates and retrieval for domain operations should generally be encapsulated within domain-specific repositories.

### Controllers

- Controllers call repositories directly for read operations. Do not introduce an intermediate service layer for data retrieval.
- Controllers may orchestrate straightforward write operations using domain entities and repositories.
- Controllers are responsible for HTTP concerns and lightweight orchestration, not business logic.

### Domain Logic and Services

- Business rules and invariants should reside within domain entities wherever practical.
- Do not introduce pass-through services that merely delegate calls to repositories.
- Introduce application services when orchestration becomes sufficiently complex to warrant extraction from a controller or when orchestration must be reused.
- Introduce domain services when business logic does not naturally belong to an individual domain entity.
- Services should be focused on specific operations or responsibilities (e.g., CancelOrderService) rather than mirroring repository interfaces.

Additional abstractions must be justified by actual complexity or demonstrated need, not anticipated future requirements.

### Domain Integrity

Domain entities are behavioral models, not merely mutable representations of persisted data.

Business invariants must be enforced by the domain wherever they can be expressed within it. Changes to business-significant state should occur through meaningful domain operations rather than unrestricted property assignment.

API request models may represent incoming data but must not substitute for domain entities or be persisted without appropriate domain validation.

Application services coordinate domain behavior; they do not replace it. Repositories persist and retrieve domain state; they do not determine valid business state.

Reuse should emerge from cohesive responsibilities and meaningful contracts, not from grouping operations around a common entity type.

### Orchestration and Extraction

Do not extract orchestration solely because it resides in a controller. Conversely, do not retain logic in a controller when it belongs to a domain entity, domain service, repository, or independently meaningful application service.

Architectural compliance is determined by the appropriate placement of responsibilities, not merely by the presence of prescribed layers.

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