```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method        | Mode       | Mean      | Error     | StdDev    | Gen0   | Allocated |
|-------------- |----------- |----------:|----------:|----------:|-------:|----------:|
| **Synchronous**   | **NoListener** |  **51.44 ns** |  **79.74 ns** |  **4.371 ns** |      **-** |         **-** |
| CompletedTask | NoListener |  57.76 ns |  82.49 ns |  4.522 ns | 0.0043 |      72 B |
| **Synchronous**   | **Recorded**   | **319.71 ns** | **303.27 ns** | **16.623 ns** | **0.0467** |     **784 B** |
| CompletedTask | Recorded   | 273.07 ns | 486.53 ns | 26.668 ns | 0.0510 |     856 B |
| **Synchronous**   | **SampledOut** |  **64.56 ns** |  **86.65 ns** |  **4.750 ns** |      **-** |         **-** |
| CompletedTask | SampledOut |  68.62 ns |  69.65 ns |  3.818 ns | 0.0043 |      72 B |
