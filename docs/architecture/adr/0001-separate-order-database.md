# ADR 0001: Separate database for the Order API

## Status

Accepted

## Context

The starting architecture had the monolith and the Order API share one Azure SQL database and EF Core context definition. While implementing the Order API (orders and order items), we needed to decide where its tables and migrations live. Sharing a database means sharing one EF migrations history, coupling the deployment and schema changes of two independently deployable applications.

## Alternatives considered

1. **Shared database, shared context definition.** Matches the original baseline, but couples schema changes and migrations across both applications.
2. **Shared database, separate migrations history table for the Order API.** Reduces migration conflicts, but both services can still read each other's tables, and the data ownership boundary remains unenforced.
3. **Separate database for the Order API (chosen).**

## Decision

The Order API uses its own Azure SQL database (connection string `RobotStoreOrders`), its own `OrderContext`, and its own EF Core migrations under `RobotStore.Order.Api/Migrations`. The monolith's database, context, and migrations are unchanged.

## Consequences

- Order schema changes and deployments are independent of the monolith.
- The Order API is the only owner of order data; other services must use its HTTP contract.
- Order items reference products by `ProductId` only, with no database foreign key, and the Order API does not currently validate that products exist or copy product details. This must be addressed when ordering workflows are defined.
- Operations spanning orders and monolith data are not atomic.
- Additional infrastructure is required: a new database per environment, a migration step for the Order API in CI/CD, and connection-string configuration. None of this has been provisioned or added to the pipelines yet.
