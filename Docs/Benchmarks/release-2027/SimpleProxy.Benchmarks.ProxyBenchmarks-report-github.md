```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method                   | Mean        | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| DirectSync               |   0.7719 ns |   2.2461 ns |  0.1231 ns |   1.02 |    0.20 |      - |         - |          NA |
| PlainProxy               |   2.0043 ns |   2.3624 ns |  0.1295 ns |   2.64 |    0.38 |      - |         - |          NA |
| InterceptedSync          |  28.2011 ns |  52.0693 ns |  2.8541 ns |  37.14 |    5.92 |      - |         - |          NA |
| DirectCompletedTask      |   5.0818 ns |  15.0856 ns |  0.8269 ns |   6.69 |    1.30 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |  35.8297 ns |  65.9669 ns |  3.6159 ns |  47.18 |    7.52 | 0.0043 |      72 B |          NA |
| DirectYieldingTask       | 307.0214 ns | 426.1535 ns | 23.3589 ns | 404.31 |   60.00 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 443.2159 ns | 474.9201 ns | 26.0320 ns | 583.66 |   83.03 | 0.0172 |     295 B |          NA |
| CreateWarmProxy          | 119.4456 ns |  98.0464 ns |  5.3743 ns | 157.30 |   21.77 | 0.0072 |     120 B |          NA |
