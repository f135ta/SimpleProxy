# Public API visibility audit

Implementation details now use internal or protected access wherever application configuration, extension contracts, generated consumer code and framework discovery allow it

| Area | Narrowed access |
|---|---|
| Runtime implementation | ParameterContractAspect is internal; aspect bindings, registrations, shared layouts and ownership construction expose only internal members |
| Proxy state | Services and result-change bookkeeping are internal; operation plans use protected internal access; disposal checks and cleanup plumbing are protected |
| Plan metadata | Site, awaited-capability and observer-capability bookkeeping are internal; IsEmpty remains public for generated dispatch |
| Compiler implementation | ProxyIncrementalGenerator is internal; source-emitter entry points and internal source-model construction/properties are internal |
| Optional packages | Cache-key helpers, cache storage and structured logging helpers are internal |
| EF examples | DatabaseContext and User are internal; public constructors/properties required by reflection and EF conventions remain public |
| Executable examples | Sample/consumer implementation types are internal and executable Main methods are private |

## Required public surface

- Proxy, configuration, service registration and selecting attributes are application entry points
- MethodAspect, AsyncMethodAspect, invocation contexts, method metadata, lifecycle enums and hook interfaces support application-defined aspects
- Cache/logging/diagnostics/unit-of-work aspects and IUnitOfWorkFactory/UnitOfWorkFactory remain public because applications register or replace them directly
- AopPipeline, AspectPlan, AspectScope, ArgumentValue, NoResult, generated registry/factory contracts, ownership and typed invoker/argument interfaces must remain accessible to generated code compiled in a separate consumer assembly
- CancellationTokenIndex is used by the separately packaged cache implementation and remains public metadata
- Interface implementations and overrides retain the visibility required by their contracts; constructors used by DI/reflection retain public constructor access even when their containing type is internal
- Public test fixtures and benchmark entry points remain public where discovery or public benchmark signatures require them

Only the named SimpleProxy.Tests assembly receives internal access to Core and the generator for focused verification. Consumer assemblies receive no friend access

## Generated code and namespace organisation

The existing interface-folder move is preserved. Interface types now live under SimpleProxy.Core.Aop.Interfaces; generated constructors, argument storage and target invokers reference that namespace explicitly. Generated proxies call inherited protected helpers directly and no longer expose the redundant Scope alias

Preview 4 requires rebuilding consumer assemblies containing generated proxies. Public implementation details from earlier previews have been narrowed deliberately. Application-facing registration and custom aspect contracts remain available

## Verification

- Full Release solution build with warnings as errors: zero warnings/errors
- 178 discovered tests passed, zero skipped
- API tests check hidden implementation types, non-public bookkeeping and required generated-code contracts
- Real compiler-driver tests verify unrelated consumers cannot access internal services, plan lookup or parameter-contract implementation
- All five 2027.0.0-preview.4 packages passed content/dependency inspection and the standalone package-only consumer
- Sample passed, including caching, contracts, Task and ValueTask operations
- The package-only consumer verifies actual discovery of the internal generator and compilation without friend access

The previous 59-case throughput/allocation run and retained-memory probes remain evidence for the Preview 3 compact runtime snapshot. They were preserved rather than rerun for this accessibility and namespace pass; no new performance result is claimed

No commit, push, package publication or pull request submission has occurred

## Unit-of-work interface organisation

The factory contract is preserved under SimpleProxy.UnitOfWork.Interfaces.IUnitOfWorkFactory. Runtime, tests and the standalone package consumer use the moved interface. Update consumer imports when upgrading

## Preview 5 generated metadata

`MethodSite.FindGeneratedMethod` is public infrastructure because generated code calls it from the consumer assembly. Its reflection contract requires generated metadata roots; application aspects should read the existing cached `MethodSite` properties instead. `AspectScope.Initialize` accepts the generated implementation resolver without adding per-instance storage. Rebuild consumer assemblies when upgrading

All five Preview 5 packages enable AOT/trimming compatibility analysis. The four-package native consumer verifies Core, caching, logging and diagnostics; unit-of-work verification remains managed and EF deployment requirements are documented separately

Generated registry registration also accepts an implementation metadata resolver. GeneratedProxyRegistry<TContract>.FindImplementation remains public for generated consumer assemblies and combines library/application mappings without per-instance storage

## Preview 6 feature surface

InvocationStateKey<T> and SetState/TryGetState on both contexts expose typed per-call data. MethodAspect.UsesAsynchronousHooks selects optional awaited dispatch during binding. ITargetInvocationObserver scopes ambient state around the actual service invocation; it remains public for custom aspects and generated consumer execution. The existing target-result observer has a default InvocationFailed callback before per-caller error hooks

TraceAttribute/TracingInterceptor and static CacheInterceptor.Invalidate overloads are intentional application APIs. CoalesceMisses is an opt-in cache option. Analyzer and code-fix implementation helpers remain compiler tooling; only the exported IDE provider is public for host discovery. Consumer assemblies containing generated proxies must be rebuilt
