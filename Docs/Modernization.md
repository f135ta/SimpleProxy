# 2027 migration and release verification

The implementation now uses independently authored source-generated interface proxies. The replaced emitter, its async adapter, resources and implementation-specific notices have been removed. There is no runtime emit fallback

## Migration

- Target .NET 11 and use an SDK compatible with the bundled generator
- Keep `EnableSimpleProxy` and the three `Add*WithProxy` registration methods. Their constructors now come from generated consumer code
- Replace `IMethodInterceptor.BeforeInvoke`/`AfterInvoke` with `MethodAspect.Before`/`After`, using generic typed invocation contexts
- Replace asynchronous void hooks with `AsyncMethodAspect` hooks returning `ValueTask`
- Use `invocation.Result` for logical results; asynchronous hooks see the result value rather than a task object
- Use `WithAspectOrder(AspectOrder.Nested)` or `Sequential` instead of custom ordering strategy objects. Cleanup always unwinds entered aspects
- Unconfigured interception annotations fail during proxy construction instead of silently skipping behaviour
- Configure services before building the provider. Each service collection has one immutable SimpleProxy configuration
- A proxied concrete target is no longer separately registered as an owning service. Register shared aliases explicitly with a deliberate ownership policy
- Keep temporary invocation state in the context. Reused aspect instances must be thread-safe
- Unit-of-work methods accept their concrete registered `DbContext` type. Use `[UnitOfWork(typeof(MyContext), SaveChanges = true)]`. Configure query tracking on the context; the old unused tracking flag is removed
- The built-in cache is proxy-local and bounded. Mutable/complex keys require a custom aspect. It does not provide distributed invalidation. CacheAttribute.CoalesceMisses optionally shares concurrent Task<T>/ValueTask<T> misses within one proxy, method and key; see the [feature guide](FeatureGuide.md) for cancellation and capacity limits
- Use `System.Text.Json` for application serialization. This implementation has no JSON serialization dependency or object-serialization cache key

## Verified locally

- Release solution builds without warnings or errors
- 211 runtime/compiler/consumer tests pass with no skipped tests
- Generated DI lifetimes, target/aspect ownership, failed binding, asynchronous-only cleanup and collectible non-disposable transients
- Method and parameter metadata precedence, inherited/default/explicit/generic contracts, accessors/events, reference argument copy-back and boxed framework targets
- Argument/result mutation, bypass, awaited hooks, ordering, failures, recovery, cleanup, cancellation and concurrent invocation state
- Bounded argument-aware caching, expiry without sleeps, cached null, concurrent misses, numeric/date representation keys and zero-allocation warmed no-argument hits
- Parameter contracts on interface/implementation parameters and setters, including allocation-free nullable checks
- Structured logging, original failure identity, concurrent timing and allocation-free disabled logging/diagnostics
- Awaited EF saves, save cancellation/failures and separate concurrent caller contexts
- All five packages are built and inspected by `eng/Verify-Package.ps1`. Its package-only consumer exercises all five packages: synchronous/asynchronous result replacement, parameter contracts, cache composition, disabled logging/diagnostics and registered EF context injection using an isolated cache
- Real compiler-driver tests cover supported signatures, actionable unsupported-contract diagnostics, deterministic output, automatic roots, naming collisions and referenced-library generation
- The sample runs without prompts or sleeps, checks interface-selected caching and validation, and exercises suspended Task and inline ValueTask operations
- The [Windows/Ubuntu CI workflow](../.github/workflows/ci.yml) runs build, tests, sample and package verification; see [GitHub Actions](https://github.com/f135ta/SimpleProxy/actions) for the latest status
- Ten alternating fresh-process probes per version compare first provider use and retained managed memory. Allocation falls substantially; shared plans and embedded scope state also reduce retained storage below the original baseline in the one-operation probe. Both versions release non-disposable transient proxies while the provider stays alive
- All 86 current-release throughput/allocation cases completed, including 4/12/32-method services with one or three aspects and batches invoking every operation. Frozen before/after sources and binary fingerprints are preserved separately; see [current measurements](Benchmarks/release-2027.md) and [historical comparisons](Performance.md). The package comparison predates source replacement and uses the same .NET 11 environment; it is not a measurement of the historical .NET Core runtime

## Compatibility boundary

The 2027 release supports Native AOT and trimming for generated proxies with compiler-visible concrete implementations. Generated metadata roots and implementation mappings replace the unsupported interface-map lookup. Real fully trimmed and native Windows x64 executables pass; application aspects and EF models/providers still need compatible deployment configuration. See [native deployment](NativeDeployment.md) for verification commands and limits

## Release status

The five stable 2027.0.0 packages are [published on NuGet.org](https://www.nuget.org/packages/SimpleProxy/2027.0.0). A standalone consumer restored all five from the public feed and passed its integration checks. Downloaded package contents match the locally verified runtime, generator and IDE tools

## Earlier development milestones

The following notes describe earlier source snapshots. Current release verification is documented above and in the [release notes](ReleaseNotes.md)

## Preview 2 memory changes

Immutable operation plans are shared by configuration and target metadata, while generated wrappers embed activation/ownership state. Arbitrary convention predicates retain per-proxy selection. Rebuild assemblies containing generated proxies when upgrading from earlier previews; generated infrastructure signatures and the byte-sized InvocationStage representation changed

## Preview 3 compact layouts

Complete contract plan arrays are shared across compatible proxies, with dense activation slots only for selected aspects. Retained storage no longer grows with method count in the measured workloads. Compatible immutable arrays are reused while preserving lifecycle and predicate/validation ordering. Rebuild assemblies containing generated proxies when upgrading from earlier previews

## Preview 4 visibility changes

Implementation types and members are internal or protected where possible. Custom aspect and application registration contracts remain public, as do the infrastructure types referenced by generated consumer code. Interface contracts now use SimpleProxy.Core.Aop.Interfaces. Rebuild consumer assemblies containing generated proxies when upgrading

See [public API audit](PublicApi.md) for retained public contracts and verification

## Inspection cleanup

All eleven projects were inspected with ReSharper command-line tools: 69 warnings reduced to zero through fixes and justified local exceptions. Informational style suggestions remain visible. The Release build, 178 tests, all five packages, package-only consumer and sample pass

See [inspection audit](InspectionAudit.md) for scope, raw-report details and limits. Earlier performance measurements remain tied to their preserved source snapshot

The unit-of-work factory contract now uses SimpleProxy.UnitOfWork.Interfaces.IUnitOfWorkFactory; update imports when rebuilding consumers

## Preview 6 configuration and state

See [new features](FeatureGuide.md) for compile-time checks, typed invocation state, optional tracing and cache controls. The main package now embeds a separate IDE code-fix assembly alongside its generator. Defaults preserve ordinary caching; sharing and tracing are opt-in. The inline state slot increases suspended call storage by eight bytes while removing dictionary/boxing allocation for small scalar state
