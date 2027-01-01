```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method                   | Mean          | Error       | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |--------------:|------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| DirectSync               |     0.7426 ns |   0.1036 ns |  0.0809 ns |     1.01 |    0.15 |      - |         - |          NA |
| PlainProxy               |   192.0955 ns |  28.1081 ns | 21.9450 ns |   261.45 |   39.39 | 0.0134 |     224 B |          NA |
| InterceptedSync          |   875.5273 ns | 107.6808 ns | 84.0701 ns | 1,191.61 |  164.81 | 0.1526 |    2608 B |          NA |
| DirectCompletedTask      |     5.4054 ns |   0.6063 ns |  0.4733 ns |     7.36 |    0.98 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |   936.4980 ns | 118.6117 ns | 92.6042 ns | 1,274.60 |  178.67 | 0.1640 |    2784 B |          NA |
| DirectYieldingTask       |   296.5170 ns |   8.9340 ns |  6.4598 ns |   403.57 |   42.28 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 1,944.6473 ns |  28.5980 ns | 18.9158 ns | 2,646.71 |  272.89 | 0.1678 |    2888 B |          NA |
| CreateWarmProxy          |   413.1608 ns |  50.3749 ns | 36.4244 ns |   562.32 |   74.87 | 0.0525 |     880 B |          NA |
