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
| DirectRead                    |  0.9726 ns | 0.1978 ns | 0.1544 ns |  1.02 |    0.22 |         - |          NA |
| DisabledLoggingAndDiagnostics | 58.3599 ns | 4.2846 ns | 3.3451 ns | 61.42 |   10.04 |         - |          NA |
| WarmCacheHit                  | 65.5329 ns | 7.4928 ns | 5.4178 ns | 68.97 |   11.95 |         - |          NA |
