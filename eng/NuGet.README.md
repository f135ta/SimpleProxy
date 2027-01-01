# SimpleProxy 2027.0.0

**Fast, simple aspect-oriented programming for .NET 11**

Keep logging, caching, validation and other cross-cutting policies out of your service methods. SimpleProxy generates typed interface proxies at build time, with synchronous and awaited hooks, argument/result changes, ordering, recovery and cleanup

## Install

```sh
dotnet add package SimpleProxy --version 2027.0.0
# Optional built-in caching
dotnet add package SimpleProxy.Caching --version 2027.0.0
```

The core package contains the compiled runtime, source generator, configuration analyzer and IDE fixes. No separate generator installation is needed. Optional packages are SimpleProxy.Caching, SimpleProxy.Logging, SimpleProxy.Diagnostics and SimpleProxy.UnitOfWork

## Apply a built-in aspect

```csharp
services.EnableSimpleProxy(options =>
    options.AddInterceptor<CacheAttribute, CacheInterceptor>());
services.AddScopedWithProxy<IPriceService, PriceService>();

public interface IPriceService
{
    [Cache(MillisecondsToExpire = 60000)]
    int GetPrice(int productId);
}
```

Import SimpleProxy.Extensions and the relevant optional package namespace. Parameter contracts are in SimpleProxy.Core.Contracts. Services use the caller's dependency scope; owned targets are disposed once

## Create a custom interceptor

Inherit MethodAspect for synchronous hooks or AsyncMethodAspect when hooks themselves await work. Create an attribute inheriting SimpleProxy.Attributes.MethodInterceptionAttribute, then map it with AddInterceptor<TAttribute, TInterceptor>()

```csharp
public sealed class DoubleAttribute : MethodInterceptionAttribute { }

public sealed class DoubleInterceptor : MethodAspect
{
    public override void Validate(MethodSite site)
    {
        var result = site.Method.ReturnType;
        if (result != typeof(int) && result != typeof(Task<int>) && result != typeof(ValueTask<int>))
        {
            throw new InvalidOperationException("Double requires an integer result");
        }
    }

    public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
    {
        var value = ArgumentValue.Cast<TResult, int>(invocation.Result);
        invocation.Result = ArgumentValue.Cast<int, TResult>(value * 2);
    }
}
```

These types use SimpleProxy.Core.Aop and SimpleProxy.Attributes. Register AddInterceptor<DoubleAttribute, DoubleInterceptor>() and put [Double] on an interface or implementation method. TResult is the logical result, including for Task<int> and ValueTask<int>

## Features and deployment

- Typed per-call state with InvocationStateKey<T>, SetState and TryGetState
- Optional ActivitySource tracing through TraceAttribute and TracingInterceptor; source name SimpleProxy
- Explicit CacheInterceptor.Invalidate(proxy) or per-method invalidation
- Opt-in CacheAttribute.CoalesceMisses for bounded Task<T>/ValueTask<T> miss sharing
- Compiler diagnostics and IDE fixes for invalid built-in declarations

Native AOT and fully trimmed deployment are supported for generated interface proxies with compiler-visible implementations. Real .NET 11 Windows x64 executables are verified using packed libraries. Runtime-only targets, variance-only conversions and arbitrary runtime generic construction are outside that support. Custom aspects and EF Core models/providers retain their own deployment requirements

Self-calls, constructors and arbitrary existing class methods are outside the interface boundary. Cached references are shared; use immutable results. Miss sharing stays within one proxy/method/key. Waiter cancellation does not cancel the producer; producer work must not recursively await its own shared key

Performance depends on workload and aspect code. Small scalar invocation state can avoid allocation; managed or multiple values may allocate. The inline slot adds eight bytes to suspended invocation storage

## Release measurements

Fresh **2027.0.0** measurements on .NET 11.0.1 / Windows x64, Ryzen 9 8945HX. BenchmarkDotNet ShortRun: one launch, three warmups and three measured iterations; **86 cases** cover calls, awaited hooks, built-ins, tracing, state and larger interfaces

| Warm workload | Mean | Allocated per operation |
|---|---:|---:|
| Intercepted synchronous call | 28.20 ns | 0 B |
| Completed `Task<int>` call | 35.83 ns | 72 B |
| Inline `ValueTask<int>` call | 25.13 ns | 0 B |
| Enabled operation timing | 66.53 ns | 0 B |
| Warm synchronous cache hit | 81.90 ns | 0 B |
| Synchronous tracing, no listener | 51.44 ns | 0 B |
| Synchronous tracing, recorded / no exporter | 319.71 ns | 784 B |
| Warm target + proxy creation | 119.45 ns | 120 B |

Typed state uses **0 B versus 240 B** for one scalar and **40 B versus 248 B** for the tested managed tuple, compared with the legacy string-state API in this same run

Interfaces with **4, 12 and 32 methods**, using one or three aspects, were measured too. Their synchronous and inline value-task paths remain allocation-free. Steady live storage remains **120 B with one aspect / 208 B with three**, including target and aspects and excluding shared configuration/metadata. All sampled targets became collectible after release

Miss sharing is a work-saving option: the gated eight-caller test executes the target **once instead of eight times**. It adds coordination cost: warm task-cache hits allocate 72 B normally / 160 B with sharing; gated misses allocate 520 B / 881 B per caller, including the test's task/array coordination. Use it to avoid expensive duplicate work, rather than for every cached method

Allocations include target work; completed task samples include the target's task. Short-run timing confidence intervals are wide, so these means are indicative, not a speed guarantee. Recorded tracing excludes exporter costs. Managed/multiple state values may allocate, and the inline state slot adds eight bytes to suspended invocation storage. AOT/startup performance was not measured

Full workload results and reproduction commands are included with the project source

[Project and source](https://github.com/f135ta/SimpleProxy) · [Report an issue](https://github.com/f135ta/SimpleProxy/issues) · MIT licensed
