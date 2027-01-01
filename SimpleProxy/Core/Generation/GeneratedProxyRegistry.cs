#nullable enable
namespace SimpleProxy.Core.Generation
{
    using Aop.Interfaces;
    using Configuration;
    using System;
    using System.Threading;
    using System.Reflection;

    /// <summary>
    /// Holds a generated constructor per closed interface with no runtime type lookup
    /// </summary>
    /// <typeparam name="TContract">Closed interface contract</typeparam>
    public static partial class GeneratedProxyRegistry<TContract> where TContract : class
    {
        private static GeneratedProxyFactory<TContract>? Factory;

        /// <summary>
        /// Registers a generated constructor during consumer assembly initialization
        /// </summary>
        /// <param name="factory">Statically generated constructor</param>
        /// <param name="metadataResolver">Generated implementation metadata from the registering assembly</param>
        public static void Register(GeneratedProxyFactory<TContract> factory, Func<MethodInfo, Type, MethodInfo?>? metadataResolver = null)
        {
            ArgumentNullException.ThrowIfNull(factory);

            if (!typeof(TContract).IsInterface)
            {
                throw new ArgumentException("Generated proxy contracts must be interfaces", nameof(factory));
            }

            if (metadataResolver != null)
            {
                RegisterMetadataResolver(metadataResolver);
            }

            Interlocked.CompareExchange(ref Factory, factory, null);
        }

        /// <summary>
        /// Creates an instance through the constructor registered by generated consumer code
        /// </summary>
        /// <param name="target">Target interface instance</param>
        /// <param name="services">Aspect dependency provider</param>
        /// <param name="configuration">Aspect configuration</param>
        /// <param name="ownership">Explicit target ownership or null for a borrowed target</param>
        /// <param name="disposable">Whether the wrapper exposes an explicit lifecycle</param>
        /// <returns>Generated proxy instance</returns>
        internal static TContract Create(TContract target, IServiceProvider services, SimpleProxyConfiguration configuration, IProxyOwnership? ownership, bool disposable = true)
        {
            var factory = Volatile.Read(ref Factory);

            if (factory == null)
            {
                throw new InvalidOperationException($"No generated proxy is registered for {typeof(TContract)}; enable the SimpleProxy generator and use a closed Proxy.Create or service registration call, or annotate the interface with GenerateProxy");
            }

            return factory(target, services, configuration, ownership, disposable);
        }
    }
}
