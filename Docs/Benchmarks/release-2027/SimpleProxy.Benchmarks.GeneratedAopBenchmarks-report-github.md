```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method                      | Mean        | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| DirectSync                  |   0.6045 ns |   0.1010 ns |  0.0055 ns |   1.00 |    0.01 |      - |         - |          NA |
| GeneratedSync               |  24.9066 ns |  13.8276 ns |  0.7579 ns |  41.20 |    1.13 |      - |         - |          NA |
| RegisteredSync              |  23.7305 ns |   4.4710 ns |  0.2451 ns |  39.26 |    0.47 |      - |         - |          NA |
| DirectCompletedTask         |   4.2736 ns |   3.9290 ns |  0.2154 ns |   7.07 |    0.31 | 0.0043 |      72 B |          NA |
| GeneratedCompletedTask      |  28.1217 ns |   1.2192 ns |  0.0668 ns |  46.52 |    0.38 | 0.0043 |      72 B |          NA |
| RegisteredCompletedTask     |  29.7509 ns |  12.2296 ns |  0.6703 ns |  49.22 |    1.04 | 0.0043 |      72 B |          NA |
| DirectCompletedValueTask    |   1.7637 ns |   0.2960 ns |  0.0162 ns |   2.92 |    0.03 |      - |         - |          NA |
| GeneratedCompletedValueTask |  25.1287 ns |   2.6831 ns |  0.1471 ns |  41.57 |    0.39 |      - |         - |          NA |
| DirectYieldingTask          | 279.6840 ns |  93.6924 ns |  5.1356 ns | 462.70 |    8.23 | 0.0057 |      96 B |          NA |
| GeneratedYieldingTask       | 410.0799 ns | 243.0355 ns | 13.3216 ns | 678.42 |   19.83 | 0.0172 |     294 B |          NA |
| DirectYieldingValueTask     | 369.6264 ns | 256.3981 ns | 14.0540 ns | 611.50 |   20.71 | 0.0062 |     104 B |          NA |
| GeneratedYieldingValueTask  | 419.2739 ns | 426.1741 ns | 23.3600 ns | 693.63 |   33.92 | 0.0057 |     104 B |          NA |
