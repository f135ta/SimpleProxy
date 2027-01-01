```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method             | Mode        | Mean        | Error      | StdDev     | Gen0   | Allocated |
|------------------- |------------ |------------:|-----------:|-----------:|-------:|----------:|
| **CompletedTask**      | **Synchronous** |    **30.62 ns** |   **4.504 ns** |   **3.517 ns** | **0.0043** |      **72 B** |
| CompletedValueTask | Synchronous |    28.72 ns |   2.618 ns |   2.044 ns |      - |         - |
| YieldingTask       | Synchronous |   416.29 ns |  15.058 ns |  10.888 ns | 0.0172 |     287 B |
| YieldingValueTask  | Synchronous |   448.99 ns |  10.654 ns |   7.704 ns | 0.0062 |     104 B |
| **CompletedTask**      | **Completed**   |   **129.44 ns** |   **7.058 ns** |   **5.511 ns** | **0.0134** |     **224 B** |
| CompletedValueTask | Completed   |   118.40 ns |   6.126 ns |   4.782 ns | 0.0048 |      80 B |
| YieldingTask       | Completed   |   589.19 ns |  66.764 ns |  48.275 ns | 0.0200 |     351 B |
| YieldingValueTask  | Completed   |   610.39 ns |  58.865 ns |  42.563 ns | 0.0105 |     184 B |
| **CompletedTask**      | **Suspended**   | **1,590.80 ns** | **240.552 ns** | **187.807 ns** | **0.0534** |     **984 B** |
| CompletedValueTask | Suspended   | 1,500.02 ns | 170.882 ns | 123.559 ns | 0.0381 |     741 B |
| YieldingTask       | Suspended   | 1,852.82 ns | 586.512 ns | 457.910 ns | 0.0534 |    1013 B |
| YieldingValueTask  | Suspended   | 1,668.14 ns | 236.363 ns | 170.906 ns | 0.0458 |     846 B |
