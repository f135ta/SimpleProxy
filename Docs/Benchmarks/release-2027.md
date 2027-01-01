# SimpleProxy 2027.0.0 measurements

Measured 1 January 2027 on Windows 11 x64, AMD Ryzen 9 8945HX, .NET SDK 11.0.101 / runtime 11.0.1, concurrent workstation GC. BenchmarkDotNet 0.15.8 uses an explicit net11.0 toolchain in isolated processes. The ShortRun job has one launch, three warmup and three measured iterations

All 86 cases completed without failed or missing measurements. The tables below retain each mean, 99.9% confidence-interval half-width (`Error`), standard deviation and managed bytes allocated per operation. Three iterations can produce wide intervals; use these as workload measurements rather than proof of a universal speed advantage. There is no new comparison against the previous external proxy engine and no native-throughput/startup claim

Fresh **2027.0.0** measurements on .NET 11.0.1 / Windows x64, Ryzen 9 8945HX. BenchmarkDotNet ShortRun: one launch, three warmups and three measured iterations; **86 cases** cover calls, awaited hooks, built-ins, tracing, state and larger interfaces

| Warm workload | Mean | Allocated per operation |
|---|---:|---:|
| Intercepted synchronous call | 28.20 ns | 0 B |
| Completed `Task<int>` call | 35.83 ns | 72 B |
| Inline `ValueTask<int>` call | 25.13 ns | 0 B |
| Enabled operation timing | 66.53 ns | 0 B |
| Warm synchronous cache hit | 81.90 ns | 0 B |
| Synchronous tracing, no listener | 51.44 ns | 0 B |
| Synchronous tracing, recorded / no exporter | 319.71 ns | 784 B |
| Warm target + proxy creation | 119.45 ns | 120 B |

Typed state uses **0 B versus 240 B** for one scalar and **40 B versus 248 B** for the tested managed tuple, compared with the legacy string-state API in this same run

Interfaces with **4, 12 and 32 methods**, using one or three aspects, were measured too. Their synchronous and inline value-task paths remain allocation-free. In these validation/counter/result-policy fixtures, steady live storage remains **120 B with one aspect / 208 B with three**, including target and aspects and excluding shared configuration/metadata. All sampled proxy instances became collectible after release

Miss sharing is a work-saving option: the gated eight-caller test executes the target **once instead of eight times**. It adds coordination cost: warm task-cache hits allocate 72 B normally / 160 B with sharing; gated misses allocate 520 B / 881 B per caller, including the test's task/array coordination. Use it to avoid expensive duplicate work, rather than for every cached method

Allocations include target work; completed task samples include the target's task. Short-run timing confidence intervals are wide, so these means are indicative, not a speed guarantee. Recorded tracing excludes exporter costs. Managed/multiple state values may allocate, and the inline state slot adds eight bytes to suspended invocation storage. AOT/startup performance was not measured

[Full results, confidence intervals and reproduction commands](release-2027.md)

## Methodology and limits

- Timings cover warmed calls on this host; generated metadata, DI configuration and cold-start costs are not included in steady calls
- Zero bytes means no measured managed allocation in that operation, not zero process memory or allocation in arbitrary user aspects
- Task cases include target allocations; inline ValueTask cases avoid the target Task allocation
- Enabled timing uses an enabled no-output logger; a real sink adds its own cost
- Tracing has isolated no-listener, sampled-out and recorded modes; recorded activities have no exporter
- Cache miss bursts start eight calls against one unique key, confirm eight ordinary target executions or one shared execution before releasing a common gate, then await all callers. OperationsPerInvoke=8 reports per caller and includes harness task, completion-source and array coordination; this is not external I/O latency
- Composite fixtures use 4/12/32-method interfaces, one validation aspect or validation/counter/result aspects, single calls and batches touching every method
- Compiler diagnostics and IDE fixes are build/editor tooling, not per-call runtime features
- Retention is a separate six-case process holding 10,000 proxies per configuration through full collection, releasing them while the provider remains alive, then checking weak samples. Initial shared initialization noise is visible in the first case; subsequent cases retain 120/208 bytes per proxy. Shared warmed plans/configuration and measurement arrays are excluded; this is not working set or cold-start memory
- Typed scalar and tuple comparisons use both state APIs in the current runtime; they are not different release binaries. The eight-byte suspended-frame tradeoff is established by the preserved earlier state-change comparison

[Retention samples](release-2027-retention.json) · [Measured source and binary hashes](release-2027-fingerprint.json)

## Reproduce

```powershell
dotnet run --project Benchmarks/SimpleProxy.Benchmarks -c Release -- --filter '*' --artifacts artifacts/benchmarks/release-2027
dotnet run --project Benchmarks/SimpleProxy.Benchmarks -c Release --no-build -- --retention
```

The recorded hashes identify the measured source snapshot. Subsequent release README/package metadata edits do not change invocation code. Complete process logs and the measured source archive are retained in the local review bundle

## ApplicationAspectBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.ApplicationAspectBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.ApplicationAspectBenchmarks-report.csv)

| Method                        | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| DirectRead                    |  1.115 ns |  2.975 ns | 0.1631 ns |  1.02 |    0.19 |         - |          NA |
| DisabledLoggingAndDiagnostics | 78.275 ns | 86.423 ns | 4.7371 ns | 71.25 |   10.31 |         - |          NA |
| WarmCacheHit                  | 81.902 ns | 74.817 ns | 4.1010 ns | 74.55 |   10.56 |         - |          NA |


## AsyncAspectBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.AsyncAspectBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.AsyncAspectBenchmarks-report.csv)

| Method             | Mode        | Mean        | Error        | StdDev     | Gen0   | Allocated |
|------------------- |------------ |------------:|-------------:|-----------:|-------:|----------:|
| **CompletedTask**      | **Synchronous** |    **48.65 ns** |    **13.454 ns** |   **0.737 ns** | **0.0043** |      **72 B** |
| CompletedValueTask | Synchronous |    27.72 ns |     7.239 ns |   0.397 ns |      - |         - |
| YieldingTask       | Synchronous |   436.26 ns |   653.329 ns |  35.811 ns | 0.0172 |     294 B |
| YieldingValueTask  | Synchronous |   472.33 ns |   260.178 ns |  14.261 ns | 0.0057 |     104 B |
| **CompletedTask**      | **Completed**   |   **136.08 ns** |   **355.047 ns** |  **19.461 ns** | **0.0138** |     **232 B** |
| CompletedValueTask | Completed   |   126.12 ns |   105.315 ns |   5.773 ns | 0.0052 |      88 B |
| YieldingTask       | Completed   |   588.17 ns |   405.043 ns |  22.202 ns | 0.0210 |     360 B |
| YieldingValueTask  | Completed   |   592.59 ns |   442.809 ns |  24.272 ns | 0.0114 |     192 B |
| **CompletedTask**      | **Suspended**   | **1,695.31 ns** | **2,706.922 ns** | **148.376 ns** | **0.0534** |     **998 B** |
| CompletedValueTask | Suspended   | 1,449.61 ns | 1,901.353 ns | 104.220 ns | 0.0381 |     749 B |
| YieldingTask       | Suspended   | 1,495.01 ns |   538.047 ns |  29.492 ns | 0.0610 |    1021 B |
| YieldingValueTask  | Suspended   | 1,747.02 ns | 1,035.985 ns |  56.786 ns | 0.0458 |     855 B |


## CacheSharingBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.CacheSharingBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.CacheSharingBenchmarks-report.csv)

| Method            | Mean      | Error     | StdDev    | Gen0   | Gen1   | Allocated |
|------------------ |----------:|----------:|----------:|-------:|-------:|----------:|
| OrdinaryHit       |  80.24 ns | 154.25 ns |  8.455 ns | 0.0043 |      - |      72 B |
| SharedHit         | 181.37 ns |  66.25 ns |  3.631 ns | 0.0095 |      - |     160 B |
| OrdinaryMissBurst | 647.01 ns | 803.02 ns | 44.016 ns | 0.0305 | 0.0038 |     520 B |
| SharedMissBurst   | 762.78 ns | 574.88 ns | 31.511 ns | 0.0525 | 0.0086 |     881 B |


## CompositeBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.CompositeBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.CompositeBenchmarks-report.csv)

| Method             | Shape  | Aspects | Mean         | Error         | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |------- |-------- |-------------:|--------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| **DirectSync**         | **Small**  | **1**       |     **4.316 ns** |     **8.4160 ns** |   **0.4613 ns** |   **1.01** |    **0.13** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 1       |    33.323 ns |    69.3282 ns |   3.8001 ns |   7.78 |    1.03 |      - |         - |          NA |
| CompletedTask      | Small  | 1       |    51.993 ns |    52.9951 ns |   2.9048 ns |  12.13 |    1.22 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Small  | 1       |    38.094 ns |    57.4075 ns |   3.1467 ns |   8.89 |    1.01 |      - |         - |          NA |
| MixedOperations    | Small  | 1       |   155.361 ns |   179.8868 ns |   9.8602 ns |  36.26 |    3.76 | 0.0043 |      72 B |          NA |
| CreateWarm         | Small  | 1       |   139.889 ns |    46.7864 ns |   2.5645 ns |  32.65 |    2.91 | 0.0072 |     120 B |          NA |
|                    |        |         |              |               |             |        |         |        |           |             |
| **DirectSync**         | **Small**  | **3**       |     **4.316 ns** |     **6.8892 ns** |   **0.3776 ns** |   **1.01** |    **0.11** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 3       |    68.287 ns |    77.8908 ns |   4.2695 ns |  15.91 |    1.51 |      - |         - |          NA |
| CompletedTask      | Small  | 3       |    91.568 ns |    78.6137 ns |   4.3091 ns |  21.33 |    1.87 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Small  | 3       |    86.619 ns |   121.4739 ns |   6.6584 ns |  20.18 |    2.06 |      - |         - |          NA |
| MixedOperations    | Small  | 3       |   361.778 ns |   747.8403 ns |  40.9917 ns |  84.27 |   10.55 | 0.0086 |     144 B |          NA |
| CreateWarm         | Small  | 3       |   218.995 ns |   290.3824 ns |  15.9168 ns |  51.01 |    5.10 | 0.0124 |     208 B |          NA |
|                    |        |         |              |               |             |        |         |        |           |             |
| **DirectSync**         | **Medium** | **1**       |     **4.747 ns** |     **0.9812 ns** |   **0.0538 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 1       |    34.643 ns |    64.0895 ns |   3.5130 ns |   7.30 |    0.64 |      - |         - |          NA |
| CompletedTask      | Medium | 1       |    41.872 ns |   117.5453 ns |   6.4431 ns |   8.82 |    1.18 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Medium | 1       |    34.869 ns |    55.8669 ns |   3.0623 ns |   7.35 |    0.56 |      - |         - |          NA |
| MixedOperations    | Medium | 1       |   496.698 ns | 1,159.8098 ns |  63.5731 ns | 104.64 |   11.64 | 0.0038 |      72 B |          NA |
| CreateWarm         | Medium | 1       |   164.111 ns |   411.4353 ns |  22.5522 ns |  34.57 |    4.13 | 0.0072 |     120 B |          NA |
|                    |        |         |              |               |             |        |         |        |           |             |
| **DirectSync**         | **Medium** | **3**       |     **3.683 ns** |     **0.3241 ns** |   **0.0178 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 3       |    54.679 ns |     1.0493 ns |   0.0575 ns |  14.84 |    0.06 |      - |         - |          NA |
| CompletedTask      | Medium | 3       |    66.476 ns |    15.4878 ns |   0.8489 ns |  18.05 |    0.21 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Medium | 3       |    61.325 ns |     4.7183 ns |   0.2586 ns |  16.65 |    0.09 |      - |         - |          NA |
| MixedOperations    | Medium | 3       |   893.414 ns |   136.9815 ns |   7.5084 ns | 242.55 |    2.04 | 0.0086 |     144 B |          NA |
| CreateWarm         | Medium | 3       |   313.901 ns |    67.5365 ns |   3.7019 ns |  85.22 |    0.94 | 0.0124 |     208 B |          NA |
|                    |        |         |              |               |             |        |         |        |           |             |
| **DirectSync**         | **Large**  | **1**       |     **3.671 ns** |     **0.4688 ns** |   **0.0257 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 1       |    33.049 ns |    73.1548 ns |   4.0099 ns |   9.00 |    0.95 |      - |         - |          NA |
| CompletedTask      | Large  | 1       |    41.708 ns |   103.9171 ns |   5.6960 ns |  11.36 |    1.35 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Large  | 1       |    34.935 ns |    80.4461 ns |   4.4095 ns |   9.52 |    1.04 |      - |         - |          NA |
| MixedOperations    | Large  | 1       | 1,444.064 ns | 2,787.9532 ns | 152.8171 ns | 393.42 |   36.13 | 0.0038 |      72 B |          NA |
| CreateWarm         | Large  | 1       |   194.962 ns |    25.3813 ns |   1.3912 ns |  53.12 |    0.46 | 0.0072 |     120 B |          NA |
|                    |        |         |              |               |             |        |         |        |           |             |
| **DirectSync**         | **Large**  | **3**       |     **3.683 ns** |     **0.3783 ns** |   **0.0207 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 3       |    57.611 ns |     6.4921 ns |   0.3559 ns |  15.64 |    0.11 |      - |         - |          NA |
| CompletedTask      | Large  | 3       |    69.148 ns |    10.7281 ns |   0.5880 ns |  18.77 |    0.17 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Large  | 3       |    60.743 ns |     8.3360 ns |   0.4569 ns |  16.49 |    0.13 |      - |         - |          NA |
| MixedOperations    | Large  | 3       | 2,606.860 ns |    13.9689 ns |   0.7657 ns | 707.79 |    3.46 | 0.0076 |     144 B |          NA |
| CreateWarm         | Large  | 3       |   557.797 ns |   162.8818 ns |   8.9281 ns | 151.45 |    2.23 | 0.0124 |     208 B |          NA |


## DiagnosticsStateBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.DiagnosticsStateBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.DiagnosticsStateBenchmarks-report.csv)

| Method        | Mean     | Error    | StdDev   | Allocated |
|-------------- |---------:|---------:|---------:|----------:|
| EnabledTiming | 66.53 ns | 34.50 ns | 1.891 ns |         - |


## GeneratedAopBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.GeneratedAopBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.GeneratedAopBenchmarks-report.csv)

| Method                      | Mean        | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| DirectSync                  |   0.6045 ns |   0.1010 ns |  0.0055 ns |   1.00 |    0.01 |      - |         - |          NA |
| GeneratedSync               |  24.9066 ns |  13.8276 ns |  0.7579 ns |  41.20 |    1.13 |      - |         - |          NA |
| RegisteredSync              |  23.7305 ns |   4.4710 ns |  0.2451 ns |  39.26 |    0.47 |      - |         - |          NA |
| DirectCompletedTask         |   4.2736 ns |   3.9290 ns |  0.2154 ns |   7.07 |    0.31 | 0.0043 |      72 B |          NA |
| GeneratedCompletedTask      |  28.1217 ns |   1.2192 ns |  0.0668 ns |  46.52 |    0.38 | 0.0043 |      72 B |          NA |
| RegisteredCompletedTask     |  29.7509 ns |  12.2296 ns |  0.6703 ns |  49.22 |    1.04 | 0.0043 |      72 B |          NA |
| DirectCompletedValueTask    |   1.7637 ns |   0.2960 ns |  0.0162 ns |   2.92 |    0.03 |      - |         - |          NA |
| GeneratedCompletedValueTask |  25.1287 ns |   2.6831 ns |  0.1471 ns |  41.57 |    0.39 |      - |         - |          NA |
| DirectYieldingTask          | 279.6840 ns |  93.6924 ns |  5.1356 ns | 462.70 |    8.23 | 0.0057 |      96 B |          NA |
| GeneratedYieldingTask       | 410.0799 ns | 243.0355 ns | 13.3216 ns | 678.42 |   19.83 | 0.0172 |     294 B |          NA |
| DirectYieldingValueTask     | 369.6264 ns | 256.3981 ns | 14.0540 ns | 611.50 |   20.71 | 0.0062 |     104 B |          NA |
| GeneratedYieldingValueTask  | 419.2739 ns | 426.1741 ns | 23.3600 ns | 693.63 |   33.92 | 0.0057 |     104 B |          NA |


## InvocationStateBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.InvocationStateBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.InvocationStateBenchmarks-report.csv)

| Method        | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| LegacyScalar  | 39.191 ns |  3.266 ns | 0.1790 ns |  1.00 |    0.01 | 0.0143 |     240 B |        1.00 |
| TypedScalar   |  2.851 ns |  3.392 ns | 0.1859 ns |  0.07 |    0.00 |      - |         - |        0.00 |
| LegacyManaged | 50.589 ns | 63.720 ns | 3.4927 ns |  1.29 |    0.08 | 0.0148 |     248 B |        1.03 |
| TypedManaged  |  5.355 ns |  6.239 ns | 0.3420 ns |  0.14 |    0.01 | 0.0024 |      40 B |        0.17 |


## ProxyBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.ProxyBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.ProxyBenchmarks-report.csv)

| Method                   | Mean        | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| DirectSync               |   0.7719 ns |   2.2461 ns |  0.1231 ns |   1.02 |    0.20 |      - |         - |          NA |
| PlainProxy               |   2.0043 ns |   2.3624 ns |  0.1295 ns |   2.64 |    0.38 |      - |         - |          NA |
| InterceptedSync          |  28.2011 ns |  52.0693 ns |  2.8541 ns |  37.14 |    5.92 |      - |         - |          NA |
| DirectCompletedTask      |   5.0818 ns |  15.0856 ns |  0.8269 ns |   6.69 |    1.30 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |  35.8297 ns |  65.9669 ns |  3.6159 ns |  47.18 |    7.52 | 0.0043 |      72 B |          NA |
| DirectYieldingTask       | 307.0214 ns | 426.1535 ns | 23.3589 ns | 404.31 |   60.00 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 443.2159 ns | 474.9201 ns | 26.0320 ns | 583.66 |   83.03 | 0.0172 |     295 B |          NA |
| CreateWarmProxy          | 119.4456 ns |  98.0464 ns |  5.3743 ns | 157.30 |   21.77 | 0.0072 |     120 B |          NA |


## TracingBenchmarks

[Full table](release-2027/SimpleProxy.Benchmarks.TracingBenchmarks-report-github.md) · [CSV](release-2027/SimpleProxy.Benchmarks.TracingBenchmarks-report.csv)

| Method        | Mode       | Mean      | Error     | StdDev    | Gen0   | Allocated |
|-------------- |----------- |----------:|----------:|----------:|-------:|----------:|
| **Synchronous**   | **NoListener** |  **51.44 ns** |  **79.74 ns** |  **4.371 ns** |      **-** |         **-** |
| CompletedTask | NoListener |  57.76 ns |  82.49 ns |  4.522 ns | 0.0043 |      72 B |
| **Synchronous**   | **Recorded**   | **319.71 ns** | **303.27 ns** | **16.623 ns** | **0.0467** |     **784 B** |
| CompletedTask | Recorded   | 273.07 ns | 486.53 ns | 26.668 ns | 0.0510 |     856 B |
| **Synchronous**   | **SampledOut** |  **64.56 ns** |  **86.65 ns** |  **4.750 ns** |      **-** |         **-** |
| CompletedTask | SampledOut |  68.62 ns |  69.65 ns |  3.818 ns | 0.0043 |      72 B |
