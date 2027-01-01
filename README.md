<p align="center">
  <img src="assets/simpleproxy-logo-wide.png" alt="SimpleProxy" width="640">
</p>

# SimpleProxy (Massive update!)

**Fast, simple aspect-oriented programming for .NET**

Keep logging, caching, validation and error handling out of your business logic. Write that behaviour once, then apply it to the service methods that need it

## New for 2027

Rebuilt for **.NET 11**, with proxies generated when your application builds. **Castle.Core, Castle.Core.AsyncInterceptor and Newtonsoft.Json have been removed**

- Add logging, caching and validation with attributes
- Write your own interceptors to run code before or after a call, change results or handle errors
- Works with synchronous methods, `Task` and `ValueTask`
- Use your existing Microsoft dependency injection setup
- Catch invalid built-in settings while you code, with compiler warnings and IDE fixes
- Publish with Native AOT or trimming

**2027.0.0 is available on [NuGet](https://www.nuget.org/packages/SimpleProxy/2027.0.0)** · [Download the compiled package](https://www.nuget.org/api/v2/package/SimpleProxy/2027.0.0)

## How it works

Interceptors run before and after your service method, with separate hooks for errors and cleanup

```mermaid
flowchart TD
    Caller["Your application calls a service"] --> Before["Before hooks<br/>Log the call or validate inputs"]
    Before --> Service["Your service method<br/>Runs your business logic"]
    Service -- "Success" --> After["After hooks<br/>Log or change the result"]
    Service -- "Error" --> Exception["OnException hooks<br/>Handle or log the error"]
    After --> Finally["Finally hooks<br/>Clean up"]
    Exception --> Finally
    Finally --> Result["Your application receives the result or error"]
    classDef intercept fill:#f3f3f3,stroke:#c93030,stroke-width:2px,color:#222
    classDef normal fill:#f3f3f3,stroke:#777,color:#222
    class Before,After,Exception,Finally intercept
    class Caller,Service,Result normal
```

## Get started

Install the package for the features you want. The core library and code generator are included automatically

```sh
dotnet add package SimpleProxy.Caching --version 2027.0.0
```

This service loads a price once, then returns the cached result for matching calls:

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SimpleProxy.Caching;
using SimpleProxy.Core.Contracts;
using SimpleProxy.Extensions;

var services = new ServiceCollection();
services.EnableSimpleProxy(options => options.AddInterceptor<CacheAttribute, CacheInterceptor>());
services.AddScopedWithProxy<IPriceService, PriceService>();

await using (var provider = services.BuildServiceProvider())
{
    await using (var scope = provider.CreateAsyncScope())
    {
        var prices = scope.ServiceProvider.GetRequiredService<IPriceService>();
        Console.WriteLine(await prices.GetAsync("SKU-123"));
        Console.WriteLine(await prices.GetAsync("SKU-123")); // Cached; the service runs once
    }
}

public interface IPriceService
{
    [Cache(MillisecondsToExpire = 30000, MaximumEntries = 256)]
    Task<decimal> GetAsync([NotEmpty] string sku);
}

public sealed class PriceService : IPriceService
{
    public Task<decimal> GetAsync(string sku)
    {
        Console.WriteLine($"Loading price for {sku}");
        return Task.FromResult(19.95m); // Replace with your database or API call
    }
}
```

`[NotEmpty]` rejects an empty product code. `[Cache]` keeps each result for 30 seconds

## Choose your features

| Package | Use it to |
|---|---|
| [SimpleProxy](https://www.nuget.org/packages/SimpleProxy/2027.0.0) | Custom interceptors, input validation and service registration |
| [SimpleProxy.Logging](https://www.nuget.org/packages/SimpleProxy.Logging/2027.0.0) | Log service calls, errors and cancellations |
| [SimpleProxy.Diagnostics](https://www.nuget.org/packages/SimpleProxy.Diagnostics/2027.0.0) | Measure execution time and connect calls to distributed traces |
| [SimpleProxy.Caching](https://www.nuget.org/packages/SimpleProxy.Caching/2027.0.0) | Cache results, clear cached values and optionally share concurrent requests |
| [SimpleProxy.UnitOfWork](https://www.nuget.org/packages/SimpleProxy.UnitOfWork/2027.0.0) | Save EF Core changes after successful calls |

## Write your own interceptor

Create an attribute, write the behaviour and register the pair. This example changes a result from `21` to `42` without changing the service:

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SimpleProxy.Attributes;
using SimpleProxy.Core.Aop;
using SimpleProxy.Extensions;

var services = new ServiceCollection();
services.EnableSimpleProxy(options => options.AddInterceptor<DoubleAttribute, DoubleInterceptor>());
services.AddTransientWithProxy<ICounter, Counter>();

using (var provider = services.BuildServiceProvider())
{
    Console.WriteLine(provider.GetRequiredService<ICounter>().Read()); // 42
}

public interface ICounter
{
    [Double]
    int Read();
}

public sealed class Counter : ICounter
{
    public int Read() => 21;
}

[AttributeUsage(AttributeTargets.Method)]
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

Use `Before`, `After`, `OnException` and `Finally` for your own behaviour. For methods returning `Task<T>` or `ValueTask<T>`, result hooks work with `T`. Use `AsyncMethodAspect` when your hooks need to await work

[More examples: custom state, tracing and cache controls](Docs/FeatureGuide.md)

## Performance

**86 benchmarks** cover simple calls, larger services, async work, caching and tracing. These results were measured on .NET 11.0.1 / Windows x64 with a Ryzen 9 8945HX:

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

Typed state reduced the tested allocations from **240 B to 0 B** for a scalar and **248 B to 40 B** for a managed tuple

Test services with 4, 12 and 32 methods retained **120 B with one aspect / 208 B with three**, including the proxy, target and aspects, excluding shared metadata

Results vary with your application and hardware. [Full results, tradeoffs and how to run the benchmarks](Docs/Benchmarks/release-2027.md)

## Native AOT and trimming

Publish your app as a native executable with Native AOT, or use trimming to remove unused code. Both work with SimpleProxy and have been tested on **Windows x64 with .NET 11**

Your service classes must be available when the app builds. Custom interceptors and dependencies such as EF Core have their own AOT requirements. [Setup and limitations](Docs/NativeDeployment.md)

## Good to know

Calling `Save()` through SimpleProxy runs its interceptors. If `Save()` calls another method on the same service, that internal call isn't intercepted. Constructors aren't intercepted either

Cached objects are reused between calls; avoid changing them

Upgrading from the original library? Start with the [migration guide](Docs/Modernization.md)

## .NET versions

This release targets **.NET 11**. We plan to update SimpleProxy each year alongside .NET

## Build

```sh
dotnet build SimpleProxy.sln -c Release
dotnet test "Unit Tests/SimpleProxy.Tests/SimpleProxy.Tests.csproj" -c Release
```
