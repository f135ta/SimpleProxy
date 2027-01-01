```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method            | Mean      | Error     | StdDev    | Gen0   | Gen1   | Allocated |
|------------------ |----------:|----------:|----------:|-------:|-------:|----------:|
| OrdinaryHit       |  80.24 ns | 154.25 ns |  8.455 ns | 0.0043 |      - |      72 B |
| SharedHit         | 181.37 ns |  66.25 ns |  3.631 ns | 0.0095 |      - |     160 B |
| OrdinaryMissBurst | 647.01 ns | 803.02 ns | 44.016 ns | 0.0305 | 0.0038 |     520 B |
| SharedMissBurst   | 762.78 ns | 574.88 ns | 31.511 ns | 0.0525 | 0.0086 |     881 B |
