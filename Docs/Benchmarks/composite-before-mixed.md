```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method          | Shape  | Aspects | Mean       | Error    | StdDev   | Gen0   | Allocated |
|---------------- |------- |-------- |-----------:|---------:|---------:|-------:|----------:|
| **MixedOperations** | **Small**  | **1**       |   **124.3 ns** |  **1.72 ns** |  **1.24 ns** | **0.0043** |      **72 B** |
| **MixedOperations** | **Small**  | **3**       |   **266.3 ns** |  **2.56 ns** |  **1.85 ns** | **0.0086** |     **144 B** |
| **MixedOperations** | **Medium** | **1**       |   **390.3 ns** |  **2.91 ns** |  **2.11 ns** | **0.0043** |      **72 B** |
| **MixedOperations** | **Medium** | **3**       |   **892.7 ns** |  **7.13 ns** |  **5.16 ns** | **0.0086** |     **144 B** |
| **MixedOperations** | **Large**  | **1**       | **1,284.6 ns** |  **8.26 ns** |  **5.97 ns** | **0.0038** |      **72 B** |
| **MixedOperations** | **Large**  | **3**       | **2,519.5 ns** | **18.25 ns** | **12.07 ns** | **0.0076** |     **144 B** |
