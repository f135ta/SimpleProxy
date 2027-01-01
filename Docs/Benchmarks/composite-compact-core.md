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
| DirectSync               |   0.3827 ns |  0.0070 ns |  0.0050 ns |   1.00 |    0.02 |      - |         - |          NA |
| PlainProxy               |   1.6127 ns |  0.0209 ns |  0.0138 ns |   4.21 |    0.06 |      - |         - |          NA |
| InterceptedSync          |  22.9010 ns |  0.0787 ns |  0.0569 ns |  59.84 |    0.76 |      - |         - |          NA |
| DirectCompletedTask      |   3.8856 ns |  0.2238 ns |  0.1747 ns |  10.15 |    0.46 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |  28.4360 ns |  0.2654 ns |  0.1755 ns |  74.31 |    1.03 | 0.0043 |      72 B |          NA |
| DirectYieldingTask       | 276.7122 ns |  6.0202 ns |  4.3530 ns | 723.08 |   14.14 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 377.4974 ns | 13.7469 ns | 10.7327 ns | 986.44 |   29.63 | 0.0162 |     286 B |          NA |
| CreateWarmProxy          |  90.8752 ns |  0.5855 ns |  0.4571 ns | 237.47 |    3.18 | 0.0072 |     120 B |          NA |
