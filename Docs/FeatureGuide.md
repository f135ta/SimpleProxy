# SimpleProxy 2027 features

## Catch configuration mistakes earlier

The bundled analyzer checks built-in declarations while you edit and during builds. Diagnostics use the actual attribute symbols, including aliases

| Rule | Checks | IDE action |
|---|---|---|
| SP1001 | Negative cache expiry, nonpositive capacity, miss sharing on synchronous methods, undefined log levels | Replace the option with an explicit default |
| SP1002 | Resultless cache methods, reference arguments and unsupported mutable keys | Remove the incompatible cache annotation |
| SP1003 | NotEmpty on non-string inputs, input contracts on out parameters | Remove the incompatible contract |
| SP1004 | Invalid/open context types or missing exact context parameters | Remove the incompatible unit-of-work annotation |

These are warnings with normal editorconfig severity controls. Runtime guards remain in place. Dynamic configuration and arbitrary custom aspect behavior cannot be fully checked during compilation

Code fixes ship inside the main package as a separate compiler-tool assembly. They add no runtime dependency and require no separate installation. Automated tests run the real Roslyn analyzer, apply its document edits and compile the corrected source; a manual IDE session has not been exercised

## Typed invocation state

Create one reusable key per value owned by your aspect, then use it from synchronous or awaited hooks:

```csharp
private static readonly InvocationStateKey<long> Started = new();

// Before
invocation.SetState(Started, Stopwatch.GetTimestamp());

// Finally
if (invocation.TryGetState(Started, out var started))
{
    var elapsed = Stopwatch.GetElapsedTime(started);
    // Send elapsed to your metric or diagnostic sink
}
```

Keys distinguish missing values from stored defaults or nulls. A first reference-free value of up to eight bytes stays inline. Other single values use one typed holder; multiple keys spill to shared overflow storage. Struct values keep their exact field types rather than being boxed. Legacy string state remains available and interoperates with typed state

Hooks serialize state updates within a call; typed mutation is not a concurrent collection API. Separate invocations remain isolated. Timing now uses typed state

The inline slot adds eight bytes to invocation storage, including suspended frames. In the measured yielding-task workload allocation rose by eight bytes per call. Live-proxy fields are unchanged

## Optional distributed tracing

```csharp
configuration.AddAspect<TraceAttribute, TracingInterceptor>(order: -100);

[Trace]
public Task<Order> ReadAsync(int id, CancellationToken cancellationToken);
```

Subscribe to the `SimpleProxy` activity source, for example with OpenTelemetry's `AddSource(TracingInterceptor.ActivitySourceName)`. You can also register tracing as a global aspect

Tracing records the method and target type, preserves the parent trace, flows into target work across awaits and restores the caller's ambient activity when the target returns its awaitable. Spans close on success, failure and cancellation. Unhandled failures include the exception type, without automatically recording messages, arguments or results

No listener means no activity or state allocation on the measured warmed synchronous path. An attached listener controls sampling and may incur framework sampling costs even when it declines an activity. This follows the [ActivitySource instrumentation model](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs)

## Cache invalidation and shared misses

```csharp
[Cache(CoalesceMisses = true, MaximumEntries = 256)]
public Task<Order> ReadAsync(int id, CancellationToken cancellationToken);

CacheInterceptor.Invalidate(service); // All cached methods on this proxy
CacheInterceptor.Invalidate(service, operation); // One exact contract MethodInfo
```

Sharing is opt-in for `Task<T>` and `ValueTask<T>`. Callers on the same proxy, closed method and immutable key can await one producer. Completed raw results still pass through each caller's entered completion hooks. Primary failures are shared before individual recovery or translation. Place handling/tracing aspects outside the cache when they must observe failures raised during cache entry

A waiter's cancellation stops that wait; the producer's token controls its target work. Producer failure or cancellation releases the key for retry and is not cached. A later aspect that bypasses the target produces no shared raw result: waiters retry their own entry path

Invalidation detaches the old store. Existing callers may finish with their old outcome, while subsequent calls use fresh storage; an old completion cannot refill the new cache. Pass the generated proxy instance and use a closed contract method for generic operation invalidation

Completed entries and distinct shared in-flight keys are each bounded by MaximumEntries. Excess distinct misses run independently. Sharing stays within one proxy; producer work must not recursively await the same proxy/method/key. Ordinary caching keeps its synchronous fast path when sharing is off

All features pass the deployed native/trimmed consumer checks. Application dependencies retain the [native deployment requirements](NativeDeployment.md)
