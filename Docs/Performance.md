# SimpleProxy 2027 performance

The current release has a fresh complete 86-case run, including tracing, cache sharing, typed state and multi-method services. See [2027.0.0 results and limits](Benchmarks/release-2027.md). The source-specific measurements below are historical comparisons, retained for provenance

## Historical shared-plan memory comparison

Measurement snapshot: Preview 3 compact runtime. Preview 4 subsequently narrows accessibility and preserves the interface namespace reorganisation; 178 tests and package checks pass separately. These historical benchmark results were not rerun for that pass

Complete contract plan arrays are now shared, and activation slots include only the aspect types selected by that service. Each proxy retains one plan-array reference; adding interface methods no longer adds fields to every live wrapper. Shared arrays reuse compatible immutable plans; lifecycle loops retain their existing ordering, partial-entry and exception behavior

| Methods | One aspect, before → current | Three aspects, before → current |
|---:|---:|---:|
| 4 | 144 → 120 B | 312 → 208 B |
| 12 | 208 → 120 B | 376 → 208 B |
| 32 | 368 → 120 B | 536 → 208 B |

Before uses the Preview 2 generated-proxy runtime; current uses the Preview 3 compact shared-array runtime. These are median retained managed bytes per live service, including its wrapper, target and proxy-owned aspects. Ten fresh processes per implementation each hold 10,000 proxies per configuration through full collection, then release them while keeping the provider alive. Every weak sample became unreachable. Medians were stable across all ten processes; the four-method/three-aspect range was 208.00–208.40 B, while the other final cases were identical; shared warmed configuration/metadata and the measurement arrays are excluded. This measures steady live storage, not process working set or total cold-start memory. Shared method metadata and generated/JIT code still grow with method count; the constant sizes apply to each additional live proxy

## Realistic method and aspect combinations

The three generated contracts expose 4, 12 and 32 operations, including inherited members. The workload performs deterministic customer-account calculations with validation, an interlocked operation counter and logical-result transformation. Eight unrelated aspect mappings are registered before the selected aspects. One-aspect cases use validation; three-aspect cases use all three policies

MixedOperations invokes every operation in the selected contract, including Task and ValueTask methods. Each row below is an entire batch; larger batches execute more calls, so compare before/current within each row

| Methods | Aspects | Mixed batch before | Mixed batch current | Change in mean |
|---:|---:|---:|---:|---:|
| 4 | 1 | 124.29 ns | 125.47 ns | +1.0% |
| 4 | 3 | 266.27 ns | 253.57 ns | -4.8% |
| 12 | 1 | 390.33 ns | 408.44 ns | +4.6% |
| 12 | 3 | 892.69 ns | 903.44 ns | +1.2% |
| 32 | 1 | 1284.63 ns | 1289.59 ns | +0.4% |
| 32 | 3 | 2519.51 ns | 2484.87 ns | -1.4% |

The six mixed-batch mean changes range from -4.8% to +4.6%. A lower mean is faster. These results show a substantial memory/construction improvement, with workload-dependent throughput trade-offs; they do not establish strictly unchanged speed on every path

## Construction and allocation

| Methods | Aspects | Warm construction before | Current | Bytes allocated before → current |
|---:|---:|---:|---:|---:|
| 4 | 1 | 182.28 ns | 97.74 ns | 144 → 120 B |
| 4 | 3 | 322.72 ns | 163.56 ns | 312 → 208 B |
| 12 | 1 | 412.59 ns | 114.56 ns | 208 → 120 B |
| 12 | 3 | 567.65 ns | 247.55 ns | 376 → 208 B |
| 32 | 1 | 1013.71 ns | 156.34 ns | 368 → 120 B |
| 32 | 3 | 1387.00 ns | 469.39 ns | 536 → 208 B |

Synchronous calls and inline ValueTask calls allocate 0 B in every tested shape/aspect combination. Task calls allocate 72 B from the target with one aspect; result transformation creates another result task with three aspects, totaling 144 B. A mixed batch contains one such Task operation and has the same 72/144 B allocation. No new per-invocation allocation was introduced

## Verification and limits

Release solution build passed with warnings as errors; all 172 discovered tests passed, zero skipped. All five 2027.0.0-preview.3 packages passed inspection and the standalone NuGet-only integration consumer; the sample passed. New tests cover mixed/inherited roots in both initialization orders, unused registrations, instance reuse within each proxy, concurrent first construction, cleanup after failed first entry, progressive slot growth and stateful predicate/validation ordering

All 59 final benchmark cases completed: 36 composite cases and the existing 23 core/awaited/application-aspect cases. BenchmarkDotNet 0.15.8, SDK 11.0.101, .NET 11.0.1, Windows 11, Ryzen 9 8945HX; one launch, five warmups and twelve measurements requested per case. Standard outlier removal applies. Source snapshots and binary hashes preserve the measured implementations. The initial 30-case baseline source was checked unchanged and its binary hashes were recorded after execution; subsequent runs captured hashes before execution and verified them afterward

Timings have host/JIT variation; means and confidence intervals for every row are preserved in the full comparison. The 32-method single-call Task cases have 8–9% higher means, even while their allocations are unchanged and the mixed batches remain close to the earlier timings. These measurements do not establish a universal fastest design, a hard lower bound on memory, external I/O performance or all production aspect combinations

Fixed selections share complete layouts without service-provider references. Arbitrary stateful predicates still select independently for each proxy. Providers returning different derived aspect capabilities are validated and may require an independent plan array when they differ from the cached common layout. Aspects and invocation state remain proxy-local; captured contexts are not pooled

Rebuild consumer assemblies when upgrading from earlier previews because generated infrastructure changed. Ordinary JIT, fully trimmed and Native AOT Windows x64 execution are verified in Preview 5; see [deployment details](NativeDeployment.md). These throughput figures remain Preview 3 JIT measurements and do not measure native performance. Remote CI execution remains pending

## Alternatives measured

The shared-array prototype, a single-aspect straight-line lifecycle experiment, and typed shared-field layouts were measured separately. The straight-line experiment was discarded after larger mixed workloads slowed. Typed fields showed no consistent advantage over arrays. The selected implementation keeps the simpler shared-array layout, compacts only selected aspect slots, and preserves stateful convention ordering

The complete review bundle retains each experimental source snapshot, fingerprints and raw reports. Experimental filenames are identified separately in the review manifest

## Evidence

- [Full timing/allocation comparison](Benchmarks/composite-comparison.md)
- [Final composite measurements](Benchmarks/composite-compact.md)
- [Before retained-memory samples](Benchmarks/composite-before-retention.json)
- [Current retained-memory samples](Benchmarks/composite-compact-retention.json)
- [Final core cases](Benchmarks/composite-compact-core.md), [awaited cases](Benchmarks/composite-compact-async.md), [application aspects](Benchmarks/composite-compact-application.md)
- [Measured source and binary fingerprint](Benchmarks/composite-compact-fingerprint.json)

Reproduce from repository root:

```powershell
dotnet run --project Benchmarks/SimpleProxy.Benchmarks -c Release -- --filter '*CompositeBenchmarks*' --iterationCount 12 --warmupCount 5 --exporters json
1..10 | ForEach-Object {
    dotnet run --project Benchmarks/SimpleProxy.Benchmarks -c Release --no-build -- --retention
}
```

## Preview 6 feature measurements

Fresh BenchmarkDotNet ShortRun measurements compare a frozen Preview 5 source with the new state path on the same Windows/.NET 11 machine. The enabled-timing benchmark uses identical generated-proxy workloads and an enabled no-output logger. Separate state-only samples compare the legacy and typed APIs in the current runtime

| Workload | Before | After | Scope |
|---|---:|---:|---|
| Enabled timing through a real proxy | 240 B | 0 B | Preview 5 versus Preview 6 |
| One scalar state value | 240 B | 0 B | Legacy versus typed API |
| Managed tuple state | 248 B | 40 B | Legacy versus typed API |
| Synchronous interception | 0 B | 0 B | Preview 5 versus Preview 6 |
| Completed Task interception | 72 B | 72 B | Includes the benchmark target Task |
| Yielding Task interception | 287 B | 295 B | Eight-byte inline slot increases the suspended frame |
| Warm proxy creation | 120 B | 120 B | Preview 5 versus Preview 6 |

Measured enabled timing means were 131.9 ns and 64.69 ns, but short-run confidence intervals are wide. These runs establish the allocation changes under these workloads; they do not establish a reliable throughput improvement. The default proxy samples are similarly noisy. Earlier Preview 3 results remain historical source-specific evidence

The first inline slot avoids allocation for small reference-free values. Managed/large values need a typed holder; multiple keys use overflow storage. This is a per-call storage tradeoff, with no extra proxy instance field. Native throughput, distributed-system latency and exporter costs have not been measured
