# SimpleProxy 2027.0.0

SimpleProxy now creates typed interface wrappers at build time on .NET 11. The independently authored runtime replaces the previous proxy engine and adapter, and the core package includes its incremental generator

## Changes

- Reusable synchronous and awaited aspect hooks support argument/result changes, bypass, ordering, explicit recovery, exception translation and reliable cleanup
- Interface, implementation, property, event and parameter metadata participate in aspect selection, with implementation precedence and supported repeated annotations
- Scoped, transient and singleton DI registrations use the resolving provider; owned targets are released once and non-disposable transients remain collectible
- Built-in NotNull and string NotEmpty contracts validate parameters before application aspects
- Bounded proxy-local caching uses immutable scalar keys, supports cached null and absolute expiry, and composes with result-transforming hooks
- Logging uses generated structured events; diagnostics state belongs to each call; EF context injection and saves use the caller's actual scope
- Generator diagnostics cover unsupported contracts and conflicting roots; runtime dependencies for proxy generation and JSON-based cache keys are removed

## Migration

This is a breaking refresh. Consumers require .NET 11 and a compatible SDK/compiler. Replace old interceptor callbacks with MethodAspect or AsyncMethodAspect and typed contexts, replace custom ordering objects with AspectOrder, and use registered concrete EF contexts in unit-of-work methods. Configure mappings before resolving proxies; unconfigured interception attributes now fail during construction

The bundled generator discovers closed service registrations and Proxy.Create calls. GenerateProxy annotations provide explicit roots when calls are hidden behind generic helpers. Remove obsolete adapter references from consumer projects

## Verification and boundaries

The local Release solution builds with warnings treated as errors. All 211 tests pass with zero skips. All five packages pass content/dependency inspection and a standalone package-only integration check. A fresh 86-case release benchmark run covers core calls, awaited hooks, built-in aspects, typed state, tracing, cache sharing and 4/12/32-method services; full statistics, retention samples and source fingerprints are retained

Ordinary .NET 11 JIT, fully trimmed self-contained execution and Native AOT are verified on Windows x64. The Windows/Ubuntu CI workflow includes build, test and package checks plus Windows native deployment; see [GitHub Actions](https://github.com/f135ta/SimpleProxy/actions) for its latest status. See [native deployment](NativeDeployment.md) for compiler-visible target requirements and application dependency limits

Self-calls, constructors, arbitrary existing class methods and later stream/enumeration work remain outside the wrapper boundary. Reference cache results are shared; use immutable results or a custom snapshot policy. Zero allocation applies to measured warmed paths, not arbitrary application code. Shared immutable plans and embedded scope state reduce live-proxy storage, with scoped instances isolated and stateful convention selection preserved

See [migration details](Modernization.md), [issue review](IssueReview.md) and [performance evidence](Performance.md). Install the stable release from [NuGet](https://www.nuget.org/packages/SimpleProxy/2027.0.0); the core package bundles its runtime and compiler tools

## Public API audit

Narrow implementation, compiler, cache and logging helpers; hide proxy state/disposal plumbing behind internal/protected access. Preserve custom aspect and consumer-generation contracts. Existing interface-folder organisation is reflected in generated namespace references. The earlier API-audit checks are retained as historical evidence; current release validation and measurements are documented separately

See [public API audit](PublicApi.md)

## Initial inspection cleanup

All eleven projects were inspected with ReSharper command-line tools: 69 warnings reduced to zero through fixes and justified local exceptions. Informational style suggestions remain visible. The Release build, 178 tests, all five packages, package-only consumer and sample pass

See [inspection audit](InspectionAudit.md) for scope, raw-report details and limits. Earlier performance measurements remain tied to their preserved source snapshot

## Native deployment

Generated implementation mappings replace runtime interface-map lookup for compiler-visible targets. Generated roots retain method, parameter, property, event and implementation-attribute metadata, including private nested targets. Structural signatures avoid reflected generic type construction. Core and the four optional packages enable AOT/trimming compatibility analysis; compiler-only generator builds ignore application publishing settings

The native consumer runs real published executables in both deployment modes and covers generic calls, enabled logging, suspended hooks, failure, cancellation and disposal. Per-proxy fields and invocation dispatch are unchanged. EF Core models/providers and application aspects retain their own deployment requirements

Generator diagnostic **SPG001** reports unsupported contract shapes, inaccessible roots, invalid proxy names and conflicting generated roots. Resolve the reported declaration or supply an accessible closed interface before retrying the build

## Diagnostics, state, tracing and cache controls

Built-in configuration diagnostics SP1001–SP1004 and IDE document fixes are bundled with the main package. The IDE-only assembly remains separate from the generator; no runtime package dependency is added. Runtime guards remain active

Typed invocation keys preserve exact value types and support inline small scalars, one managed holder or overflow storage. Timing uses the inline path. Enabled timing falls from 240 B to 0 B per call in the measured proxy workload; a managed-state API sample falls from 248 B to 40 B. The inline slot adds eight bytes to suspended invocation frames

Tracing uses ActivitySource with target ambient-scope restoration across Task and ValueTask boundaries. Arguments, results and exception messages are not captured automatically. Cache controls invalidate whole proxy or closed-method stores and optionally coalesce bounded distinct asynchronous misses. Waiter cancellation is isolated; invalidation prevents old work from repopulating fresh storage. Entered caller hooks retain their ordering, recovery and cleanup behavior

All 211 tests pass. Native/trimmed feature consumers execute tracing, typed state, shared misses and invalidation. Rebuild consumer assemblies containing generated proxies. Details and limitations: [feature guide](FeatureGuide.md)
