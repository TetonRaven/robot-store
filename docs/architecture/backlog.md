# Architecture Backlog

Architectural questions and considerations that warrant further exploration but do not currently require a decision.

Entries are not implementation requirements or approved architectural guidance.

## Direct EF Core Access for Read Operations

**Context:** Controllers using DB context directly puts dependency on EF at that layer.

**Considerations:**
- Direct EF Core queries in controllers may be more natural for consumer-oriented retrieval.
- Repository abstractions provide persistence isolation.
- API-specific filtering can result in repository methods that mirror endpoint parameters or introduce unnecessary query abstractions.
- Domain-oriented persistence and consumer-oriented querying may warrant different approaches without formally adopting CQRS.

**Revisit when:** Implementation unfolds a bit and impact of choice is more concrete.

## Separation of API, Domain, and Persistence Models

**Context:** Separate representations frequently introduce duplicate properties and mapping code, particularly for simple resources.

**Considerations:**
- EF Core can accommodate behavioral domain entities.
- API contracts have independent responsibilities and evolution requirements.
- Shared representations can accumulate conflicting concerns, as illustrated by the `Product.ImageUrl` property and its `[NotMapped]` attribute.
- Introduce separate representations as responsibilities diverge, or establish a consistent default with justified exceptions.

**Revisit when:** Additional business behavior or API representation requirements expose meaningful conflicts.