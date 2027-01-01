# RobotStore order load test

Each [k6](https://grafana.com/docs/k6/latest/set-up/install-k6/) iteration sends one randomized order to `POST /api/orders` through the RobotStore gateway.

## Run

Install k6, start both APIs, and make sure the configured customer and product IDs exist. Use a test environment because successful requests create orders and can reserve inventory.

Run from this folder. The default test targets 10 orders per second for 2 minutes.

```sh
k6 run orders.ts
```

Override settings with `-e NAME=value`. For example, target 100 orders per second with up to 3 distinct products per order.

```sh
k6 run -e RATE=100 -e ITEMS_MAX=3 orders.ts
```

## Authentication

No token is needed when the APIs run locally with authentication off, which is the default. Otherwise, set `AUTH_TOKEN` to an access token for the RobotStore API. Your identity needs the `Api.Access` role on it; see [API authentication](../../docs/azure-authentication.md).

On macOS, copy a token to the clipboard, then run the test with it.

```sh
az account get-access-token --scope "api://<robot-store-api-client-id>/access_as_user" --query accessToken -o tsv | pbcopy
AUTH_TOKEN="$(pbpaste)" k6 run -e BASE_URL=<gateway-url> orders.ts
```

A token copied from elsewhere works too, with or without the `Bearer ` prefix. Set `AUTH_TOKEN` in front of `k6` as shown, not with `-e`, so the token stays out of your shell history and k6's process arguments. The test stops before sending requests if `AUTH_TOKEN` is set but isn't a JWT, such as when the clipboard is empty or holds something else.

The token isn't refreshed during a run. A 401 means it's missing, expired, or for a different API; a 403 means your identity lacks `Api.Access`.

## Settings

| Variable | Default | Meaning |
| --- | --- | --- |
| `AUTH_TOKEN` | None | Bearer token; see [Authentication](#authentication) |
| `BASE_URL` | `http://localhost:5158` | Gateway URL without a trailing slash |
| `RATE` | 10 | Target orders per second |
| `CUSTOMER_ID_MIN` / `CUSTOMER_ID_MAX` | 1–10 | Customer IDs |
| `PRODUCT_ID_MIN` / `PRODUCT_ID_MAX` | 1–12 | Product IDs |
| `ITEMS_MIN` / `ITEMS_MAX` | 1–5 | Distinct products per order, capped by the available IDs |
| `QUANTITY_MIN` / `QUANTITY_MAX` | 1–3 | Units per product |
| `INVALID_CUSTOMER_RATE` | 0 | Fraction of orders given an out-of-range customer ID |
| `INVALID_PRODUCT_RATE` | 0 | Fraction of orders given an out-of-range product ID |

Ranges are inclusive. Invalid rates run from 0 to 1, so `0.1` means 10%. For invalid cases, make sure IDs up to 10 beyond either end of the configured range don't exist.

Edit `orders.ts` to change the duration or virtual user limits (30 preallocated, 3,000 maximum).

## Results

The test expects HTTP 201 for valid orders and 400 for deliberately invalid orders. It checks status only. A 201 can include an order held for inventory.

Compare `http_reqs` per second with `RATE`. Check `dropped_iterations` for missed starts and `http_req_duration` for p95 latency.

## Provisional Performance Objectives

| Measure                  | Target      |
| ------------------------ | ----------- |
| P95 order latency        | < 1 second  |
| P99 order latency        | < 2 seconds |
| Unexpected HTTP failures | < 0.1%      |
| Dropped iterations       | 0           |