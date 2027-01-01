#nullable enable
namespace SimpleProxy.Core.Generation
{
    using Aop.Interfaces;
    using Configuration;
    using System;

    /// <summary>
    /// Constructs a typed generated proxy without runtime code generation
    /// </summary>
    /// <typeparam name="TContract">Proxied interface</typeparam>
    /// <param name="target">Borrowed or explicitly owned target</param>
    /// <param name="services">Resolution provider for aspect dependencies</param>
    /// <param name="configuration">Aspect selection configuration</param>
    /// <param name="ownership">Optional shared target ownership</param>
    /// <param name="disposable">Whether the wrapper exposes explicit lifecycle disposal</param>
    /// <returns>Generated interface proxy</returns>
    public delegate TContract GeneratedProxyFactory<TContract>(TContract target, IServiceProvider services, SimpleProxyConfiguration configuration, IProxyOwnership? ownership, bool disposable) where TContract : class;
}
