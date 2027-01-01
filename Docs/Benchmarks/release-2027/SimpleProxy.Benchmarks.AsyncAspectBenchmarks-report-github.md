```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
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
