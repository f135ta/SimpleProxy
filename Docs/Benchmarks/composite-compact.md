```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method             | Shape  | Aspects | Mean         | Error      | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |------- |-------- |-------------:|-----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| **DirectSync**         | **Small**  | **1**       |     **3.706 ns** |  **0.0617 ns** |  **0.0446 ns** |   **1.00** |    **0.02** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 1       |    26.868 ns |  0.3163 ns |  0.2469 ns |   7.25 |    0.10 |      - |         - |          NA |
| CompletedTask      | Small  | 1       |    31.041 ns |  0.2375 ns |  0.1855 ns |   8.38 |    0.11 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Small  | 1       |    28.754 ns |  0.3235 ns |  0.2525 ns |   7.76 |    0.11 |      - |         - |          NA |
| MixedOperations    | Small  | 1       |   125.474 ns |  1.6395 ns |  1.2800 ns |  33.86 |    0.51 | 0.0043 |      72 B |          NA |
| CreateWarm         | Small  | 1       |    97.738 ns |  1.4273 ns |  1.0320 ns |  26.38 |    0.40 | 0.0072 |     120 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Small**  | **3**       |     **3.683 ns** |  **0.0382 ns** |  **0.0276 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 3       |    55.021 ns |  0.4435 ns |  0.3207 ns |  14.94 |    0.14 |      - |         - |          NA |
| CompletedTask      | Small  | 3       |    65.443 ns |  0.7458 ns |  0.5823 ns |  17.77 |    0.20 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Small  | 3       |    59.536 ns |  0.4422 ns |  0.3452 ns |  16.16 |    0.15 |      - |         - |          NA |
| MixedOperations    | Small  | 3       |   253.566 ns |  3.2969 ns |  2.5740 ns |  68.84 |    0.83 | 0.0086 |     144 B |          NA |
| CreateWarm         | Small  | 3       |   163.557 ns |  2.0158 ns |  1.5738 ns |  44.41 |    0.52 | 0.0124 |     208 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Medium** | **1**       |     **3.672 ns** |  **0.0267 ns** |  **0.0193 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 1       |    28.138 ns |  0.1325 ns |  0.0958 ns |   7.66 |    0.05 |      - |         - |          NA |
| CompletedTask      | Medium | 1       |    31.377 ns |  0.8715 ns |  0.6804 ns |   8.54 |    0.18 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Medium | 1       |    30.643 ns |  0.4783 ns |  0.3734 ns |   8.34 |    0.11 |      - |         - |          NA |
| MixedOperations    | Medium | 1       |   408.442 ns |  6.1576 ns |  4.8074 ns | 111.23 |    1.38 | 0.0043 |      72 B |          NA |
| CreateWarm         | Medium | 1       |   114.563 ns |  1.6254 ns |  1.2690 ns |  31.20 |    0.37 | 0.0072 |     120 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Medium** | **3**       |     **3.737 ns** |  **0.0754 ns** |  **0.0589 ns** |   **1.00** |    **0.02** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 3       |    56.795 ns |  0.6646 ns |  0.5189 ns |  15.20 |    0.27 |      - |         - |          NA |
| CompletedTask      | Medium | 3       |    67.370 ns |  1.3085 ns |  1.0216 ns |  18.03 |    0.38 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Medium | 3       |    59.421 ns |  0.2285 ns |  0.1653 ns |  15.91 |    0.24 |      - |         - |          NA |
| MixedOperations    | Medium | 3       |   903.437 ns | 13.1615 ns | 10.2757 ns | 241.83 |    4.52 | 0.0086 |     144 B |          NA |
| CreateWarm         | Medium | 3       |   247.554 ns |  4.0923 ns |  3.1950 ns |  66.26 |    1.30 | 0.0124 |     208 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Large**  | **1**       |     **3.674 ns** |  **0.0343 ns** |  **0.0268 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 1       |    28.210 ns |  0.2606 ns |  0.1885 ns |   7.68 |    0.07 |      - |         - |          NA |
| CompletedTask      | Large  | 1       |    32.974 ns |  0.3278 ns |  0.2559 ns |   8.97 |    0.09 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Large  | 1       |    31.962 ns |  0.4146 ns |  0.3237 ns |   8.70 |    0.10 |      - |         - |          NA |
| MixedOperations    | Large  | 1       | 1,289.593 ns | 23.4341 ns | 18.2958 ns | 351.00 |    5.38 | 0.0038 |      72 B |          NA |
| CreateWarm         | Large  | 1       |   156.336 ns |  0.9422 ns |  0.6813 ns |  42.55 |    0.35 | 0.0072 |     120 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Large**  | **3**       |     **3.716 ns** |  **0.0834 ns** |  **0.0651 ns** |   **1.00** |    **0.02** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 3       |    55.652 ns |  0.3627 ns |  0.2831 ns |  14.98 |    0.26 |      - |         - |          NA |
| CompletedTask      | Large  | 3       |    72.686 ns |  0.9581 ns |  0.7480 ns |  19.57 |    0.38 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Large  | 3       |    60.652 ns |  0.6422 ns |  0.4644 ns |  16.33 |    0.30 |      - |         - |          NA |
| MixedOperations    | Large  | 3       | 2,484.873 ns | 19.7448 ns | 15.4154 ns | 668.90 |   11.84 | 0.0076 |     144 B |          NA |
| CreateWarm         | Large  | 3       |   469.393 ns |  9.2054 ns |  6.6561 ns | 126.35 |    2.72 | 0.0124 |     208 B |          NA |
