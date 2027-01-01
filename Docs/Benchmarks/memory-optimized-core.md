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
| DirectSync               |   0.7472 ns |  0.1216 ns |  0.0950 ns |   1.01 |    0.18 |      - |         - |          NA |
| PlainProxy               |   1.7775 ns |  0.2409 ns |  0.1742 ns |   2.41 |    0.37 |      - |         - |          NA |
| InterceptedSync          |  27.3408 ns |  3.8221 ns |  2.9840 ns |  37.14 |    5.98 |      - |         - |          NA |
| DirectCompletedTask      |   5.4535 ns |  0.7330 ns |  0.5723 ns |   7.41 |    1.17 | 0.0043 |      72 B |          NA |
| InterceptedCompletedTask |  35.0543 ns |  5.8475 ns |  4.5653 ns |  47.61 |    8.34 | 0.0043 |      72 B |          NA |
| DirectYieldingTask       | 305.8756 ns | 10.7884 ns |  8.4229 ns | 415.45 |   51.71 | 0.0057 |      96 B |          NA |
| InterceptedYieldingTask  | 420.6621 ns | 13.7641 ns |  9.1041 ns | 571.36 |   70.53 | 0.0172 |     287 B |          NA |
| CreateWarmProxy          | 228.6858 ns | 15.7842 ns | 11.4130 ns | 310.61 |   40.63 | 0.0086 |     144 B |          NA |
