# ADR 0002: Entra ID authentication and app role authorization for the APIs

## Status

Accepted

## Context

As the application evolves, its APIs require explicit authentication and authorization independent of network boundaries. Customer data (`/customers`) and order operations were open to anyone who knew the URLs. The Order API calls the monolith for customer and product data, and the monolith forwards order creation to the Order API. The customer UI reads only the product catalog, and customer-facing authentication is not yet defined.

[The localhost CORS ADR](0002-allow-localhost-cors-in-production.md) assumed bearer token authentication, independent API authorization, and no credentialed CORS. Those controls were pending.

## Alternatives considered

1. **API keys or shared secrets between services.** Simple, but they require secret distribution and rotation, and they conflict with the architectural preference for Entra ID and managed identity.
2. **Authentication only (any valid token from the tenant).** Any identity in the tenant, including unrelated managed identities and guest users, could call the APIs.
3. **Entra ID bearer tokens with a required app role, and managed identities for service calls (chosen).**
4. **Fine-grained roles or scopes per operation (for example, separate read/write roles).** This gives least privilege per caller but adds configuration with no current consumer to justify it. It can be introduced later by adding roles and endpoint policies.
5. **Microsoft.Identity.Web.** Adds Entra conveniences that aren't needed for token validation. The framework JWT bearer handler, with a tenant-specific authority, is sufficient.

## Decision

- Both APIs validate Entra ID v2.0 access tokens with `Microsoft.AspNetCore.Authentication.JwtBearer`. They accept only tokens issued by the configured tenant for the API's own client ID.
- A fallback authorization policy requires an authenticated caller holding the `Api.Access` app role on every endpoint; the same policy is used for default. Endpoints opt out explicitly with `[AllowAnonymous]`. Only `GET /api/products` does so.
- Developers and service identities receive `Api.Access` through explicit Entra app role assignments. A single role per API covers both.
- Outbound service clients (`OrderApiClient`, `ExternalCustomerProvider`, `ExternalProductProvider`) attach tokens acquired through the App Service's system-assigned managed identity (`Azure.Identity`). New service clients use the same `AddServiceAuthentication` registration.
- The anonymous catalog uses ASP.NET Core's built-in rate limiter: a fixed window per client IP. Callers holding `Api.Access` are exempt so that service traffic isn't throttled. In `Local`, where service calls may carry no token, the limit can be turned off with `RateLimiting:Anonymous:Enabled=false`; it's on by default, and other environments fail startup if it's turned off.
- Outside the `Local` environment, missing authentication or outbound scope configuration fails startup. In `Local`, if they're not configured, authentication is disabled with a startup warning, and outbound calls carry no token. This keeps local execution free of configuration and credentials.
- The security setup is duplicated in each API rather than shared through a common library, preserving independent buildability.

## Consequences

- Protected endpoints return 401 for missing or invalid tokens and 403 for valid tokens without `Api.Access`.
- Azure configuration (app registrations, role assignments, App Service settings) is required before deployment. See [Azure Configuration: API Authentication](../../azure-authentication.md).
- Any identity assigned `Api.Access` has full access to that API. Per-operation least privilege is deferred.
- The OpenAPI document (mapped in Development) also requires `Api.Access`.
- Role assignment changes can take up to 24 hours to reach managed identity callers because of token caching.
- Rate limiting is per instance and in memory. With multiple instances the effective limit scales with the instance count. Accurate per-client limits depend on forwarded headers being processed behind App Service.
- The preconditions of the localhost CORS ADR (bearer tokens, independent authorization, no credentialed CORS) are now met for the RobotStore API.
- Customer authentication and account management remain undefined. A future BFF or customer identity design will need its own decision.
