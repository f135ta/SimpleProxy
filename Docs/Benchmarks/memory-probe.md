# First-use and retained-memory comparison

Ten alternating fresh processes per implementation on the same .NET 11 host. Baseline is the frozen modernized package implementation; its source archive was byte-verified unchanged before collecting this report

| Metric, median | Baseline | Refreshed |
|---|---:|---:|
| FirstUseMilliseconds | 60.682 | 38.859 |
| FirstUseAllocatedBytes | 98,560.000 | 67,552.000 |
| BatchAllocatedBytes | 72,807,520.000 | 5,299,244.000 |
| LiveProxyBytes | 2,880,000.000 | 5,294,272.000 |
| ReleasedProxyBytes | 0.000 | 14,272.000 |
| RetainedSamples | 0.000 | 0.000 |

Each process resolves and invokes 20,000 non-disposable transient proxies, holds them through a full collection, then drops all strong references while keeping the provider alive. Sixteen weak samples per process all became unreachable. Both implementations passed the same result checksum

The refreshed implementation reduces total batch allocation, but retains more managed bytes while proxies remain strongly referenced. Cached per-proxy scopes and method/aspect plans trade retained storage for lower invocation allocation. This is not a claim that every memory measure improved

FirstUseMilliseconds includes building/configuring the provider, first resolution, initialization and first intercepted call after Main begins. It excludes operating-system process launch and earlier runtime initialization. First-use allocation and forced-GC deltas vary with runtime/DI activity; inspect raw samples and ranges in the fingerprint

Reproduce from repository root:

```powershell
./eng/Measure-Memory.ps1 -BaselineProject <path-to-frozen-baseline>/SimpleProxy/SimpleProxy.csproj -Repetitions 10
```
