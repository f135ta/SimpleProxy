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
| **DirectSync**         | **Small**  | **1**       |     **4.279 ns** |  **0.4941 ns** |  **0.3857 ns** |   **1.01** |    **0.12** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 1       |    27.149 ns |  0.2495 ns |  0.1948 ns |   6.39 |    0.55 |      - |         - |          NA |
| CompletedTask      | Small  | 1       |    39.861 ns |  6.0165 ns |  4.6973 ns |   9.38 |    1.33 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Small  | 1       |    33.966 ns |  5.5036 ns |  4.2968 ns |   8.00 |    1.19 |      - |         - |          NA |
| CreateWarm         | Small  | 1       |   182.282 ns |  0.9949 ns |  0.7768 ns |  42.91 |    3.67 | 0.0086 |     144 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Small**  | **3**       |     **3.702 ns** |  **0.0279 ns** |  **0.0202 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Small  | 3       |    57.518 ns |  0.3363 ns |  0.2001 ns |  15.54 |    0.10 |      - |         - |          NA |
| CompletedTask      | Small  | 3       |    67.425 ns |  0.6858 ns |  0.4959 ns |  18.21 |    0.16 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Small  | 3       |    65.396 ns |  1.1598 ns |  0.9055 ns |  17.67 |    0.25 |      - |         - |          NA |
| CreateWarm         | Small  | 3       |   322.724 ns | 33.1096 ns | 25.8498 ns |  87.18 |    6.73 | 0.0186 |     312 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Medium** | **1**       |     **4.242 ns** |  **0.3780 ns** |  **0.2951 ns** |   **1.00** |    **0.09** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 1       |    40.002 ns |  7.0128 ns |  5.4751 ns |   9.47 |    1.40 |      - |         - |          NA |
| CompletedTask      | Medium | 1       |    37.913 ns |  5.1582 ns |  4.0272 ns |   8.98 |    1.10 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Medium | 1       |    29.849 ns |  0.2690 ns |  0.1945 ns |   7.07 |    0.47 |      - |         - |          NA |
| CreateWarm         | Medium | 1       |   412.592 ns |  2.9224 ns |  1.9330 ns |  97.69 |    6.52 | 0.0124 |     208 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Medium** | **3**       |     **3.740 ns** |  **0.0524 ns** |  **0.0409 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Medium | 3       |    54.842 ns |  0.3390 ns |  0.2451 ns |  14.67 |    0.17 |      - |         - |          NA |
| CompletedTask      | Medium | 3       |    72.860 ns |  1.4643 ns |  1.1432 ns |  19.48 |    0.36 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Medium | 3       |    62.160 ns |  0.3672 ns |  0.2655 ns |  16.62 |    0.19 |      - |         - |          NA |
| CreateWarm         | Medium | 3       |   567.651 ns |  2.1728 ns |  1.5711 ns | 151.80 |    1.64 | 0.0219 |     376 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Large**  | **1**       |     **3.706 ns** |  **0.0297 ns** |  **0.0215 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 1       |    27.190 ns |  0.1662 ns |  0.1202 ns |   7.34 |    0.05 |      - |         - |          NA |
| CompletedTask      | Large  | 1       |    30.419 ns |  0.4007 ns |  0.2897 ns |   8.21 |    0.09 | 0.0043 |      72 B |          NA |
| CompletedValueTask | Large  | 1       |    31.926 ns |  0.3193 ns |  0.2493 ns |   8.61 |    0.08 |      - |         - |          NA |
| CreateWarm         | Large  | 1       | 1,013.708 ns |  8.0823 ns |  5.3459 ns | 273.51 |    2.04 | 0.0210 |     368 B |          NA |
|                    |        |         |              |            |            |        |         |        |           |             |
| **DirectSync**         | **Large**  | **3**       |     **3.725 ns** |  **0.0521 ns** |  **0.0345 ns** |   **1.00** |    **0.01** |      **-** |         **-** |          **NA** |
| ProxiedSync        | Large  | 3       |    58.338 ns |  0.3625 ns |  0.2621 ns |  15.66 |    0.15 |      - |         - |          NA |
| CompletedTask      | Large  | 3       |    66.801 ns |  0.8457 ns |  0.6115 ns |  17.93 |    0.22 | 0.0086 |     144 B |          NA |
| CompletedValueTask | Large  | 3       |    62.071 ns |  0.3179 ns |  0.2482 ns |  16.66 |    0.16 |      - |         - |          NA |
| CreateWarm         | Large  | 3       | 1,386.995 ns | 13.0314 ns | 10.1741 ns | 372.34 |    4.16 | 0.0305 |     536 B |          NA |
