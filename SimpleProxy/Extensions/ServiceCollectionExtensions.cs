#nullable enable
namespace SimpleProxy.Extensions
{
    using Configuration;
    using Core.Aop;
    using Core.Generation;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using System;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;

    /// <summary>
    /// Registers generated interface proxies with scope-correct aspects and target ownership
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Configures aspect selection once and registers aspect activation with the container
        /// </summary>
        /// <param name="services">Service registrations</param>
        /// <param name="options">Aspect configuration callback</param>
        /// <returns>The current services for fluent registration</returns>
        // The returned collection supports fluent registration by external consumers
        // ReSharper disable once UnusedMethodReturnValue.Global
        public static IServiceCollection EnableSimpleProxy(this IServiceCollection services, Action<SimpleProxyConfiguration> options)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(options);

            if (services.Any(descriptor => descriptor.ServiceType == typeof(SimpleProxyConfiguration)))
            {
                throw new InvalidOperationException("SimpleProxy is already configured for this service collection");
            }

            var configuration = new SimpleProxyConfiguration();
            options(configuration);

            var mappings = configuration.FreezeAspects();
            services.AddSingleton(configuration);

            foreach (var mapping in mappings)
            {
                services.TryAddTransient(mapping.AspectType);
            }

            return services;
        }

        /// <summary>
        /// Registers a fresh generated proxy and owned target for each resolution
        /// </summary>
        /// <typeparam name="TInterface">Closed interface contract</typeparam>
        /// <typeparam name="TService">Created implementation type</typeparam>
        /// <param name="services">Service registrations</param>
        /// <returns>The current services</returns>
        // The returned collection supports fluent registration by external consumers
        // ReSharper disable once UnusedMethodReturnValue.Global
        public static IServiceCollection AddTransientWithProxy<TInterface, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>(this IServiceCollection services) where TInterface : class where TService : TInterface => AddProxy<TInterface, TService>(services, ServiceLifetime.Transient);

        /// <summary>
        /// Registers one generated proxy and owned target per service scope
        /// </summary>
        /// <typeparam name="TInterface">Closed interface contract</typeparam>
        /// <typeparam name="TService">Created implementation type</typeparam>
        /// <param name="services">Service registrations</param>
        /// <returns>The current services</returns>
        // The returned collection supports fluent registration by external consumers
        // ReSharper disable once UnusedMethodReturnValue.Global
        public static IServiceCollection AddScopedWithProxy<TInterface, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>(this IServiceCollection services) where TInterface : class where TService : TInterface => AddProxy<TInterface, TService>(services, ServiceLifetime.Scoped);

        /// <summary>
        /// Registers one generated proxy and owned target for the root provider
        /// </summary>
        /// <typeparam name="TInterface">Closed interface contract</typeparam>
        /// <typeparam name="TService">Created implementation type</typeparam>
        /// <param name="services">Service registrations</param>
        /// <returns>The current services</returns>
        // The returned collection supports fluent registration by external consumers
        // ReSharper disable once UnusedMethodReturnValue.Global
        public static IServiceCollection AddSingletonWithProxy<TInterface, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>(this IServiceCollection services) where TInterface : class where TService : TInterface => AddProxy<TInterface, TService>(services, ServiceLifetime.Singleton);

        /// <summary>
        /// Tracks target creation before proxy binding can fail without a second disposable target registration
        /// </summary>
        /// <typeparam name="TInterface">Closed interface contract</typeparam>
        /// <typeparam name="TService">Created implementation type</typeparam>
        /// <param name="services">Service registrations</param>
        /// <param name="lifetime">Lifetime shared by target ownership and proxy</param>
        /// <returns>The current services</returns>
        private static IServiceCollection AddProxy<TInterface, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>(IServiceCollection services, ServiceLifetime lifetime) where TInterface : class where TService : TInterface
        {
            ArgumentNullException.ThrowIfNull(services);

            if (!typeof(TInterface).IsInterface)
            {
                throw new ArgumentException("Proxy registrations require an interface contract", nameof(TInterface));
            }

            if (!typeof(IDisposable).IsAssignableFrom(typeof(TService)) && !typeof(IAsyncDisposable).IsAssignableFrom(typeof(TService)))
            {
                services.Add(ServiceDescriptor.Describe(typeof(TInterface), static provider => GeneratedProxyRegistry<TInterface>.Create(ActivatorUtilities.CreateInstance<TService>(provider), provider, provider.GetRequiredService<SimpleProxyConfiguration>(), null, false), lifetime));
                return services;
            }

            var key = new object();

            services.Add(ServiceDescriptor.DescribeKeyed(typeof(TargetOwnership<TInterface>), key, static (provider, _) => new TargetOwnership<TInterface>(ActivatorUtilities.CreateInstance<TService>(provider)), lifetime));

            services.Add(ServiceDescriptor.Describe(typeof(TInterface), provider =>
            {
                var configuration = provider.GetRequiredService<SimpleProxyConfiguration>();
                var ownership = provider.GetRequiredKeyedService<TargetOwnership<TInterface>>(key);
                return GeneratedProxyRegistry<TInterface>.Create(ownership.Target, provider, configuration, ownership);
            }, lifetime));

            return services;
        }
    }
}
