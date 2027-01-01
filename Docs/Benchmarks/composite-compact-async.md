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
| **CompletedTask**      | **Synchronous** |    **26.83 ns** |   **0.637 ns** |   **0.497 ns** | **0.0043** |      **72 B** |
| CompletedValueTask | Synchronous |    24.89 ns |   0.102 ns |   0.067 ns |      - |         - |
| YieldingTask       | Synchronous |   391.17 ns |   9.837 ns |   6.506 ns | 0.0167 |     286 B |
| YieldingValueTask  | Synchronous |   430.95 ns |  11.829 ns |   9.235 ns | 0.0062 |     104 B |
| **CompletedTask**      | **Completed**   |    **87.04 ns** |   **1.533 ns** |   **1.197 ns** | **0.0134** |     **224 B** |
| CompletedValueTask | Completed   |    83.01 ns |   1.172 ns |   0.915 ns | 0.0048 |      80 B |
| YieldingTask       | Completed   |   488.27 ns |  19.255 ns |  15.033 ns | 0.0210 |     352 B |
| YieldingValueTask  | Completed   |   537.66 ns |  18.941 ns |  14.788 ns | 0.0105 |     184 B |
| **CompletedTask**      | **Suspended**   | **1,204.00 ns** |  **81.447 ns** |  **58.892 ns** | **0.0572** |     **990 B** |
| CompletedValueTask | Suspended   | 1,247.43 ns |  92.297 ns |  72.060 ns | 0.0420 |     742 B |
| YieldingTask       | Suspended   | 1,358.22 ns |  31.702 ns |  20.969 ns | 0.0572 |    1013 B |
| YieldingValueTask  | Suspended   | 1,465.80 ns | 165.151 ns | 119.415 ns | 0.0496 |     846 B |
