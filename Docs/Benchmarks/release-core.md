```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method                   | Mean        | Error      | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |------------:|-----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| DirectSync               |   0.6427 ns |  0.0794 ns |  0.0620 ns |   1.01 |    0.13 |      - |         - |          NA |
| PlainProxy               |   2.5429 ns |  0.2074 ns |  0.1619 ns |   3.99 |    0.45 |      - |         - |          NA |
| InterceptedSync          |  32.0060 ns |  2.8483 ns |  2.2238 ns |  50.23 |    5.83 |      - |         - |          NA |
| DirectCompletedTask      |   7.4076 ns |  0.4752 ns |  0.3143 ns |  11.63 |    1.20 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |  40.8275 ns |  3.0728 ns |  2.0325 ns |  64.08 |    6.80 | 0.0043 |      72 B |          NA |
| DirectYieldingTask       | 308.6818 ns | 11.9362 ns |  7.8951 ns | 484.47 |   47.46 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 451.0435 ns | 33.8928 ns | 24.5067 ns | 707.90 |   76.64 | 0.0162 |     287 B |          NA |
| CreateWarmProxy          | 426.5123 ns | 23.0010 ns | 16.6312 ns | 669.40 |   68.26 | 0.0315 |     528 B |          NA |
