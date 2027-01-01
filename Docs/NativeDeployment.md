# Native AOT and trimming

SimpleProxy supports Native AOT and fully trimmed deployment for generated interface proxies whose concrete implementations are visible to the consumer compilation. Windows x64 execution is verified with .NET 11. The verification app exercises the published executable, including implementation attributes, parameter names, generic methods, accessors and asynchronous aspects

## Publishing your app

Use normal closed registrations or `Proxy.Create<IService>(...)` calls so the source generator can discover the interface. Keep the implementation in the application or a referenced application library

```csharp
services.AddScopedWithProxy<IOrderService, OrderService>();
```

Publish using the normal SDK settings:

```sh
dotnet publish -c Release -r win-x64 -p:PublishAot=true
# Or a self-contained, trimmed JIT application
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishTrimmed=true -p:TrimMode=full
```

Native publishing needs the platform's native build tools. See Microsoft's [Native AOT prerequisites](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/). Other supported .NET native platforms can run the same checks, but have not been executed locally for this release

## What is preserved

The generator resolves interface implementations at compile time and emits dependency roots for the metadata used by aspects. Proxy construction no longer requires `Type.GetInterfaceMap`, which is unavailable in Native AOT. Structural parameter matching avoids constructing reflected generic types. Reflection remains in the cold metadata path to retain the existing `MethodInfo`, parameter and attribute APIs

This covers explicit and private nested implementations, inherited virtual overrides, default interface methods, closed generic service types, boxed value targets, generic methods, properties, indexers and events. Generated typed calls retain the generic instantiations used by the application. Metadata mappings from generated libraries and applications are combined independently of which proxy factory registers first. There is no extra resolver field on each proxy, and the invocation dispatch path is unchanged

The Core, caching, logging, diagnostics and unit-of-work assemblies enable the SDK's AOT and trimming compatibility analyzers. Narrow generated suppressions describe metadata roots and statically reachable generic calls; they do not disable application-wide analysis. See Microsoft's [library trimming guidance](https://learn.microsoft.com/en-us/dotnet/core/deploying/trimming/prepare-libraries-for-trimming)

## Boundaries

- Runtime-loaded or otherwise compiler-invisible implementation types are outside native support. Ordinary JIT execution retains the reflection fallback; Native AOT throws an explicit error when no generated mapping exists. Trimmed applications must use generated, compiler-visible mappings
- Register the exact closed interface implemented by the target. Targets reachable only through generic variance conversions are outside native and trimmed support
- Arbitrary runtime generic construction is outside support. Close generic services and call generic methods in statically reachable application code
- Aspects and their dependencies must themselves support trimming and Native AOT. SimpleProxy cannot preserve arbitrary reflection performed by an application aspect
- The unit-of-work adapter does not make an EF Core model or database provider native compatible. Follow EF Core's deployment requirements, including a compatible model and provider. The illustrative internal context declares EF Core's dynamic-code and trimming requirements explicitly

## Reproducing verification

```powershell
# Publishes and runs both deployment modes using project references
./eng/Verify-Native.ps1 -RuntimeIdentifier win-x64

# Verifies the packed analyzer and runtime assemblies too
./eng/Verify-Package.ps1 -PackageVersion 2027.0.0
./eng/Verify-Native.ps1 -RuntimeIdentifier win-x64 -PackageVersion 2027.0.0
```

The consumer checks explicit implementation attribute precedence, preserved parameter names, inherited and default methods, generic value/reference calls, nested generic signatures, property/event attributes, indexers, `ref`/`out`/`in` arguments, parameter contracts, cache hits, enabled structured logging and timing, cross-assembly wrappers, boxed targets, suspended asynchronous hooks, failure and cancellation identity, cleanup and exactly-once target disposal. Linker, compiler and AOT warnings fail verification

The 2027 release extends the deployed consumer with typed state across awaited hooks, ActivitySource target correlation and ambient restoration, shared asynchronous cache misses and both invalidation operations. The IDE code-fix assembly is compiler tooling and is excluded from application runtime dependencies
