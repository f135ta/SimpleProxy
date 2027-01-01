```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=12  LaunchCount=1  WarmupCount=5

```
| Method                        | Mean       | Error     | StdDev    | Ratio  | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |-----------:|----------:|----------:|-------:|--------:|----------:|------------:|
| DirectRead                    |  0.5649 ns | 0.0923 ns | 0.0720 ns |   1.01 |    0.17 |         - |          NA |
| DisabledLoggingAndDiagnostics | 68.9268 ns | 9.4959 ns | 7.4138 ns | 123.78 |   19.50 |         - |          NA |
| WarmCacheHit                  | 65.4531 ns | 3.1996 ns | 2.1163 ns | 117.54 |   14.38 |         - |          NA |
