# Azure Configuration: API Authentication

Both APIs (`RobotStore.Api` and `RobotStore.Order.Api`) validate Microsoft Entra ID bearer tokens and require the `Api.Access` app role on every endpoint except the anonymous product catalog (`GET /api/products`). Service-to-service calls authenticate with each App Service's system-assigned managed identity. See [ADR 0003](architecture/adr/0003-entra-id-api-authentication.md) for the rationale.

Repeat the steps below for each deployed environment (Development and Production), using separate app registrations per environment.

> **Order of rollout:** complete this configuration before deploying the authentication change. Outside the Local environment the APIs refuse to start without it, and the deployment verification step (`GET {AZURE_API_BASE_URL}/products`) fails.

## 1. App registrations

Create one app registration per API per environment, for example `robot-store-api-dev` and `robot-store-order-api-dev`.

For each:

1. **Supported account types:** single tenant (this directory only).
2. **Expose an API → Application ID URI:** accept the default `api://<client-id>`.
3. **Manifest:** set `api.requestedAccessTokenVersion` to `2`. The APIs validate v2.0 tokens only (issuer `https://login.microsoftonline.com/<tenant-id>/v2.0`, audience = the client ID). Without this, Entra issues v1.0 tokens, which are rejected.
4. **App roles → Create app role:**
   - Display name: `API access`
   - Allowed member types: **Both (Users/Groups + Applications)**
   - Value: `Api.Access` (must match exactly)
   - Description: `Call protected RobotStore API endpoints.`
5. **Expose an API → Add a scope** (only needed for developers calling the API with their own identity):
   - Scope name: `access_as_user`, admins only consent.
   - **Add a client application:** Azure CLI, `04b07795-8ddb-461a-bbee-02f9e1bf7b46`, authorized for `access_as_user`. This lets developers obtain tokens with `az`.
6. **Enterprise applications → (this app) → Properties:** set **Assignment required?** to **Yes**. This prevents unassigned users from obtaining tokens at all. The `Api.Access` role check in the API is the enforced control; this setting adds defense in depth.

No client secrets or certificates are needed. The APIs only validate tokens, and callers use managed identities or developer credentials.

## 2. Managed identities

Enable the **system-assigned managed identity** on both App Services (App Service → Identity). It may already be enabled for Azure SQL access.

## 3. App role assignments

Holding a valid token is not enough to call protected endpoints. Each identity must be explicitly assigned `Api.Access` on the API it calls.

| Identity | Assign `Api.Access` on | Why |
| --- | --- | --- |
| Order API managed identity | RobotStore API app registration | `ExternalCustomerProvider` (`GET /customers/{id}`) and `ExternalProductProvider` (`GET /products`, which also exempts it from anonymous rate limits) |
| RobotStore API managed identity | Order API app registration | `OrderApiClient` (`POST /orders`, `GET /orders/{id}`) |
| Authorized developers (preferably an Entra group) | Either or both, as needed per environment | Diagnostics and testing |

Users and groups: Enterprise applications → (API) → Users and groups → Add user/group → role `API access`. Assigning groups requires Entra ID P1 or higher.

Managed identities can't be assigned in the portal. Use Microsoft Graph, for example:

```bash
# Service principal object IDs
MI_SP_ID=$(az webapp identity show -g <rg> -n <order-api-app-service> --query principalId -o tsv)
API_SP_ID=$(az ad sp show --id <robot-store-api-client-id> --query id -o tsv)
ROLE_ID=$(az ad sp show --id <robot-store-api-client-id> --query "appRoles[?value=='Api.Access'].id" -o tsv)

az rest --method POST \
  --uri "https://graph.microsoft.com/v1.0/servicePrincipals/$API_SP_ID/appRoleAssignedTo" \
  --body "{\"principalId\":\"$MI_SP_ID\",\"resourceId\":\"$API_SP_ID\",\"appRoleId\":\"$ROLE_ID\"}"
```

Repeat with the RobotStore API's managed identity and the Order API's app registration. Managed identity tokens are cached for up to 24 hours, so a new or removed role assignment can take that long to apply unless the app is restarted.

## 4. App Service application settings

These identifiers aren't secrets, but they are environment-specific and are set on the App Service, not committed.

**RobotStore API** (`AZURE_WEBAPP_NAME`):

| Setting | Value |
| --- | --- |
| `Authentication__TenantId` | Directory (tenant) ID |
| `Authentication__Audience` | RobotStore API app registration client ID |
| `OrderApi__Scope` | `api://<order-api-client-id>/.default` |
| `RateLimiting__Anonymous__PermitLimit` | Optional. Requests per client IP per window (default `100`) |
| `RateLimiting__Anonymous__WindowSeconds` | Optional. Window length in seconds (default `60`) |

**Order API** (`AZURE_ORDER_WEBAPP_NAME`):

| Setting | Value |
| --- | --- |
| `Authentication__TenantId` | Directory (tenant) ID |
| `Authentication__Audience` | Order API app registration client ID |
| `RobotStoreApi__Scope` | `api://<robot-store-api-client-id>/.default` |

### Client IP for rate limiting

Anonymous rate limits are partitioned by client IP address. Behind App Service's front ends, ASP.NET Core sees the client address only when forwarded headers are processed. Confirm that `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is `true` on the RobotStore API App Service, and set it if it isn't. Otherwise all anonymous clients share one limit.

## 5. Verification

```bash
# Anonymous catalog: 200 (this is what the CD verification step calls)
curl -i "$API_BASE_URL/products"

# Protected endpoint without a token: 401
curl -i "$API_BASE_URL/customers"

# Protected endpoint as an assigned developer: 200 (403 if not assigned Api.Access)
TOKEN=$(az account get-access-token --scope "api://<robot-store-api-client-id>/access_as_user" --query accessToken -o tsv)
curl -i -H "Authorization: Bearer $TOKEN" "$API_BASE_URL/customers"
```

Placing an order through `POST /api/orders` on the RobotStore API exercises both managed identity assignments.

## Local development

In the `Local` environment, authentication is disabled when `Authentication:TenantId`/`Authentication:Audience` are not configured. The API logs a warning at startup, and outbound calls are sent without tokens when `OrderApi:Scope`/`RobotStoreApi:Scope` are not configured. Nothing needs to be configured to run both APIs locally.

To exercise real authentication locally, add the Development values to your untracked `appsettings.Local.json`. Outbound calls then use your `az login` identity through `DefaultAzureCredential`, which must hold `Api.Access` on the target API.

```json
{
  "Authentication": { "TenantId": "<tenant-id>", "Audience": "<this-api-client-id>" },
  "OrderApi": { "Scope": "api://<order-api-client-id>/.default" }
}
```

Disabling authentication applies only to the environment named `Local`. Every other environment fails at startup if authentication isn't configured.

### Anonymous rate limit

Without tokens, the RobotStore API can't tell the Order API from any other anonymous caller, so the Order API's product lookups count against the anonymous limit. To turn the limit off on your workstation, for example for load testing, add this to the RobotStore API's untracked `appsettings.Local.json` and restart it:

```json
{
  "RateLimiting": { "Anonymous": { "Enabled": false } }
}
```

The limit is on by default. The RobotStore API fails at startup if it's turned off in any environment other than `Local`.
