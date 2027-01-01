```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method                        | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| DirectRead                    |  1.115 ns |  2.975 ns | 0.1631 ns |  1.02 |    0.19 |         - |          NA |
| DisabledLoggingAndDiagnostics | 78.275 ns | 86.423 ns | 4.7371 ns | 71.25 |   10.31 |         - |          NA |
| WarmCacheHit                  | 81.902 ns | 74.817 ns | 4.1010 ns | 74.55 |   10.56 |         - |          NA |
