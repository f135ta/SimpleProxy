```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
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
