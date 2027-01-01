```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method             | Mode        | Mean        | Error     | StdDev    | Gen0   | Allocated |
|------------------- |------------ |------------:|----------:|----------:|-------:|----------:|
| **CompletedTask**      | **Synchronous** |    **37.09 ns** |  **6.533 ns** |  **5.101 ns** | **0.0043** |      **72 B** |
| CompletedValueTask | Synchronous |    32.50 ns |  2.538 ns |  1.981 ns |      - |         - |
| YieldingTask       | Synchronous |   423.08 ns |  6.776 ns |  4.900 ns | 0.0172 |     287 B |
| YieldingValueTask  | Synchronous |   434.54 ns | 18.105 ns | 14.135 ns | 0.0057 |     104 B |
| **CompletedTask**      | **Completed**   |   **108.15 ns** | **12.966 ns** | **10.123 ns** | **0.0134** |     **224 B** |
| CompletedValueTask | Completed   |    91.32 ns |  6.350 ns |  4.958 ns | 0.0048 |      80 B |
| YieldingTask       | Completed   |   537.21 ns |  8.257 ns |  5.462 ns | 0.0210 |     352 B |
| YieldingValueTask  | Completed   |   627.76 ns | 23.909 ns | 17.288 ns | 0.0105 |     184 B |
| **CompletedTask**      | **Suspended**   | **1,401.43 ns** | **80.926 ns** | **58.515 ns** | **0.0534** |     **990 B** |
| CompletedValueTask | Suspended   | 1,447.37 ns | 63.133 ns | 49.290 ns | 0.0439 |     742 B |
| YieldingTask       | Suspended   | 1,586.76 ns | 74.813 ns | 58.409 ns | 0.0534 |    1015 B |
| YieldingValueTask  | Suspended   | 1,625.03 ns | 56.335 ns | 40.734 ns | 0.0458 |     847 B |
