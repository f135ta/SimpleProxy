#nullable enable
namespace SimpleProxy
{
    using Configuration;
    using Core.Aop.Interfaces;
    using Core.Generation;
    using System;

    /// <summary>
    /// Creates source-generated aspect proxies for interface targets
    /// </summary>
    public static class Proxy
    {
        /// <summary>
        /// Wraps a target with generated typed aspect calls
        /// </summary>
        /// <typeparam name="TContract">Closed interface contract to generate</typeparam>
        /// <param name="target">Target borrowed unless explicit ownership is supplied</param>
        /// <param name="services">Provider resolving aspect dependencies in the caller's scope</param>
        /// <param name="configuration">Aspect selection configuration</param>
        /// <param name="ownership">Optional explicit target ownership</param>
        /// <returns>Generated proxy implementing the selected interface</returns>
        /// <exception cref="InvalidOperationException">No generated constructor exists for the selected contract</exception>
        public static TContract Create<TContract>(TContract target, IServiceProvider services, SimpleProxyConfiguration configuration, IProxyOwnership? ownership = null) where TContract : class
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            if (!typeof(TContract).IsInterface)
            {
                throw new ArgumentException("Proxy contracts must be interfaces; specify the intended interface type", nameof(TContract));
            }

            return GeneratedProxyRegistry<TContract>.Create(target, services, configuration, ownership);
        }
    }
}
