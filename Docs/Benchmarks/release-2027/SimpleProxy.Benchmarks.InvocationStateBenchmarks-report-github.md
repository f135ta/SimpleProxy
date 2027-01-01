```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
AMD Ryzen 9 8945HX with Radeon Graphics 2.50GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  net11-short : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=net11-short  Runtime=.NET 11  Toolchain=net11.0
IterationCount=3  LaunchCount=1  WarmupCount=3

```
| Method        | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| LegacyScalar  | 39.191 ns |  3.266 ns | 0.1790 ns |  1.00 |    0.01 | 0.0143 |     240 B |        1.00 |
| TypedScalar   |  2.851 ns |  3.392 ns | 0.1859 ns |  0.07 |    0.00 |      - |         - |        0.00 |
| LegacyManaged | 50.589 ns | 63.720 ns | 3.4927 ns |  1.29 |    0.08 | 0.0148 |     248 B |        1.03 |
| TypedManaged  |  5.355 ns |  6.239 ns | 0.3420 ns |  0.14 |    0.01 | 0.0024 |      40 B |        0.17 |
