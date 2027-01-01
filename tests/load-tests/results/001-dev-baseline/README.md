# 001 – Order Placement Performance Baseline

**Date:** 2026-12-31
**Commit:** 51ba9dd
**Environment:** Development

**Outcome** — The dev deployment failed to sustain 50 orders/sec. One trace shows exactly how a customer lookup failure prevented order placement. The runs establish a failure mode, but leave sustainable throughput and the first saturated resource unknown.

## Architecture

`RobotStore.Api` serves as both the gateway and the store API. It forwards each order to `RobotStore.Order.Api`, which calls back into the gateway application for customer validation, product lookup and inventory reservation. Each call must finish before the workflow can complete.

A successful order following the full path requires four incoming requests to the monolith and one to the Order API. At 50 orders/sec, that would put 200 requests/sec on the monolith alone. Orders that fail early generate less work.

## Infrastructure

| Resource | Configuration |
|---|---|
| Gateway and Order API | Azure App Service, F1 (Free), dev plan separate from production |
| Store database | Azure SQL, customers, products and inventory |
| Order database | Separate Azure SQL database for orders and order items |
| Load generator | k6 on a Mac, targeting the dev gateway over HTTPS |
| Observability | OpenTelemetry, Grafana metrics, traces and logs |

## Initial Data

The workload used customer IDs 1–10 and product IDs 1–12. Existing order counts, reservations and stock levels were not recorded. An order held for inventory still counts as placed and can return HTTP 201.

## Test Configuration

- [orders.ts](../../orders.ts) schedules one POST per iteration at a constant arrival rate.
- Planned duration of 2 minutes, 30 preallocated VUs and a maximum of 3,000.
- 1–5 distinct products per order, 1–3 units each, no deliberately invalid IDs.
- Planned warm-up of 30 seconds at 5 requests/sec. Completion was unverified.

## Results

| Target orders/sec | Evidence | Outcome |
|---:|---|---|
| 50 | Grafana dashboard | Stopped manually after failures began, roughly 40 seconds into the run. Gateway requests peaked near 34/sec and placements near 6/sec. |
| 100 | k6 output observed during the run | Repeated connection resets between k6 and the public endpoint. The source of the resets remains unknown. |

The dashboard shows rolling 20-second rates. The peaks occurred at different times and cannot be divided to calculate a success rate. Comparable whole-run k6 summaries were unavailable. The traces below are separate dev examples. Their timestamps do not establish which run produced them.

## Observations

### A customer lookup failed while opening a SQL connection

Trace `5cc95858…b93c3` began at 15:33:14 as displayed in Grafana. The customer request log and trace share the same trace ID.

| Operation | Duration | Finding |
|---|---:|---|
| Gateway POST /api/Orders | 58.71 s | Recorded HTTP 502 |
| Gateway HTTP client → Order API | 56.01 s | About 21 s elapsed before the Order API server span began |
| Order API POST /api/Orders | 35.14 s | Spent most of its time waiting for the customer lookup |
| Order API HTTP client → store | 31.89 s | Called the customer endpoint |
| Store GET /api/customers/3 | 31.83 s | Recorded HTTP 500 after a SQL connection timeout |

These spans overlap. The customer endpoint accounts for nearly the entire 31.89 seconds observed by its caller. The roughly 21-second gap on the earlier hop is a separate delay whose cause is unknown.

SqlClient reported a timeout during the post-login phase of connection establishment. This explains how an endpoint can stall while the SQL SELECT latency chart stays flat. A failed connection attempt can end before the command runs. The exception gives no evidence that the customer query itself took 31 seconds.

### A gateway request timed out waiting for the Order API

In a separate trace (`b21d3f5d…079c7`, 15:40:17), the gateway logged a 100-second HttpClient timeout and recorded a 502. The outbound span lasted 3m 4s and the trace covered 4m 10s. The screenshot does not explain the timing discrepancy or establish whether the order committed. Check order state before retrying a timed-out submission.

Stopping k6 may have interrupted outstanding requests. The resets, gateway timeout and customer 500 cannot all be attributed to the same cause from this evidence.

## Suspected Bottlenecks

The gateway and the endpoints it calls indirectly compete for the same application resources. If callbacks slow down, gateway requests stay open longer. More requests in flight can put further pressure on those resources. This could amplify an initial slowdown.

The trace confirms failure propagation. Proving a feedback loop or identifying the first constrained resource would require correlated App Service and Azure SQL resource measurements. A post-login timeout alone cannot distinguish database saturation from client-side delays or network issues.

## Conclusions

1. **An HTTP failure can originate in a database dependency.** The customer request reached the store and returned 500. That failure propagated through order placement as a 502. The HTTP exchange exposed the failure.
2. **Independent deployment does not guarantee independent scaling.** The Order API owns its database, yet it needs the store to complete every order. Adding Order API instances could increase pressure on the same constrained dependency.
3. **Data ownership and deployment are separate decisions.** A module can own its data before it moves into a separate process. Splitting a database alone leaves synchronous dependencies in place, and splitting a process alone can add network overhead.

## Next comparison

Establish a repeatable local baseline with the current implementation. Measure inventory transaction changes separately from any change to customer and product lookups. The dev customer failure and the slow inventory updates observed locally are distinct findings.

Event-driven customer and product projections in the order database could remove two synchronous callbacks per order. A projection hit would bypass the observed customer failure path. The trade-offs include stale price or eligibility data and recovery from missed events. Synchronous inventory reservation would still depend on the store.

Compare the highest sustained rate meeting all four objectives on the same workload and seed data. Use p95 below 1 second, p99 below 2 seconds, unexpected HTTP failures below 0.1% and zero dropped iterations. Record inventory holds separately so a change in available stock cannot masquerade as a performance improvement.