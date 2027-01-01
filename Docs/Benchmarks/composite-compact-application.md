```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method                        | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| DirectRead                    |  0.5879 ns | 0.0176 ns | 0.0137 ns |  1.00 |    0.03 |         - |          NA |
| DisabledLoggingAndDiagnostics | 57.7606 ns | 0.2192 ns | 0.1585 ns | 98.29 |    2.20 |         - |          NA |
| WarmCacheHit                  | 56.9613 ns | 0.2497 ns | 0.1806 ns | 96.93 |    2.17 |         - |          NA |
