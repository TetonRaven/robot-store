# 002 – Order Placement Performance Baseline

**Date:** 2026-12-31
**Commit:** abc1234
**Environment:** Local

The first large increase in latency occurred between 250 and 350 scheduled orders per second. **A 40% increase in offered load coincided with an 82-fold increase in p95 latency**, from 43 ms to 3.52 s. Raising the target further produced roughly the same number of completed requests and substantially longer waits.

All 159,226 completed requests returned the expected HTTP status. At the highest target, k6 could start only about one in three scheduled iterations. An HTTP error rate of zero therefore tells only part of the story.

## Results

Each target links to the k6 summary for that run. Latencies are client-side HTTP durations across the entire run.

| Target RPS | Actual RPS | Completed | Median | p95 | Dropped starts | Drop rate | Grafana |
|---:|---:|---:|---:|---:|---:|---:|:---|
| [10](10-rps/k6.txt) | 10.00 | 1,200 | 35.27 ms | 40.76 ms | 0 | 0% | [Dashboard](10-rps/dashboard.png) |
| [50](50-rps/k6.txt) | 50.00 | 6,001 | 15.70 ms | 18.61 ms | 0 | 0% | [Dashboard](50-rps/dashboard.png) |
| [250](250-rps/k6.txt) | 249.11 | 29,964 | 11.39 ms | 43.08 ms | 36 | 0.12% | [Dashboard](250-rps/dashboard.png) |
| [350](350-rps/k6.txt) | 332.49 | 40,843 | 1.69 s | 3.52 s | 1,158 | 2.76% | [Dashboard](350-rps/dashboard.png) |
| [500](500-rps/k6.txt) | 320.93 | 41,085 | 9.21 s | 10.57 s | 18,916 | 31.53% | [Dashboard](500-rps/dashboard.png) |
| [1,000](1000-rps/k6.txt) | 313.67 | 40,133 | 9.20 s | 10.75 s | 79,868 | 66.56% | [Dashboard](1000-rps/dashboard.png) |

Actual RPS is the k6 summary rate, including time spent finishing outstanding requests. Drop rate is dropped iterations divided by completed plus dropped iterations. No iterations were interrupted. Zero indicates no drops reported. Grafana shows rolling 20-second estimates, so individual points can differ from the full-run k6 results.

### Performance objectives

The objectives are p95 below 1 s, p99 below 2 s, unexpected HTTP failures below 0.1%, and zero dropped iterations.

- **10 and 50 RPS** met all four objectives. The summaries omit p99, but even the maximum durations were below 2 s.
- **250 RPS** met the latency and HTTP objectives but missed 36 starts. Peak reported usage was 60 of 3,000 possible VUs. Repeat with more VUs preallocated before attributing these drops to the application.
- **350 RPS and above** missed both latency objectives and dropped starts. Only the 500 and 1,000 RPS runs reached the 3,000 VU limit.

The highest tested rate meeting all objectives was 50 RPS. The next test jumped directly to 250 RPS, so the sustainable limit remains open. The observed plateau of roughly 315–330 completed requests/sec includes multi-second delays.

## Observations

### Inventory slowed first

At 50 RPS, inventory reservation p95 stayed near 10 ms. In the captured portion of the 250 RPS run it spiked to roughly 500 ms while customer and product calls stayed comparatively fast. At 350 RPS, inventory reservation took roughly 2–4.5 s at p95 and the SQL `UPDATE` series rose above a second. By 500 RPS, reservation p95 reached about 7 s.

[![350 RPS dashboard showing the rise in reservation and SQL UPDATE latency](350-rps/dashboard.png)](350-rps/dashboard.png)

### Read endpoints slowed too

At 500 and 1,000 RPS, customer and product endpoint latencies rose together into the seconds while their SQL SELECT durations stayed near the bottom of the chart. The SQL command timings leave much of the endpoint delay unexplained. Time spent waiting for a connection or for application resources is worth investigating.

## Suspected bottleneck

Concurrent reservations may be competing to update the same inventory rows. With an average of three distinct products per order drawn uniformly from twelve products, roughly one in four orders touches any particular product. Transactions waiting on those rows could hold connections longer and delay unrelated reads.

The dashboard groups SQL commands under `UPDATE` without identifying the table. It shows neither lock waits nor connection pool utilization. The strongest evidence points to the reservation path. The specific source of waiting remains unconfirmed.

### Relationship to the development failures

In the Azure dev trace `5cc95858…b93c3`, the customer endpoint spent 31.83 s handling a request that failed during SQL connection establishment. It returned HTTP 500 and the gateway recorded HTTP 502. The local runs show how customer latency can increase while SELECT durations remain low. They did not reproduce that SQL timeout.

Inventory pressure could connect the two observations. The dev trace establishes how the failure propagated. It leaves open whether inventory, application resource pressure or database capacity triggered the connection delay.

## Architectural implications

| Change | Expected benefit | Remaining constraint |
|---|---|---|
| Shorten the inventory transaction | Reduce the time competing reservations wait if lock duration is the bottleneck | Popular products still share inventory rows |
| Give Orders local customer and product projections | Remove two synchronous callbacks and bypass the observed customer lookup failure on projection hits | Data freshness and replay need handling. Reservation remains synchronous |
| Give Inventory its own service and database | Isolate reservation traffic and connection pools from store reads, with independent capacity where provisioned | The same competing writes can still serialize. The Order API still waits for Inventory |

**First comparison:** Repeat the 250 and 350 RPS runs with identical data and VU settings, then vary only the number of active product IDs. Seed a larger catalog for both variants. Compare orders drawn from 12 products with orders spread across the full catalog. Keep stock plentiful and the number of lines per order unchanged. If reservation latency falls and customer latency recovers, that strengthens the contention hypothesis before any service extraction.

## Test configuration

- Local k6, RobotStore.Api gateway, RobotStore.Order.Api and SQL Server. The APIs use separate store and order databases.
- The gateway forwards each order to Orders, which synchronously calls back into the gateway application for customers, products and inventory reservations.
- Two minutes per target, constant arrival rate, 30 preallocated VUs, 3,000 maximum, 30 s graceful stop.
- Configured workload of 10 customers, 12 products, 1–5 distinct products per order, 1–3 units per product and no intentional invalid requests.
- The original template specified a 30-second warm-up at 5 RPS. The captures do not establish warm-up completion, build configuration, commit, starting stock or prior order counts.
- The status check accepts HTTP 201 for orders held for inventory. Compare reserved and held counts separately in future runs.

From the load-test directory, run one target at a time. To capture p99 explicitly on the next run, include the summary flag.

```sh
k6 run --summary-trend-stats 'avg,min,med,max,p(90),p(95),p(99)' -e RATE=250 orders.ts
```
