namespace SimpleProxy.Tests.DependencyInjection
{
    using System.Threading.Tasks;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies proxy registration lifetimes and interface attribute discovery
    /// </summary>
    [TestFixture]
    public class ProxyRegistrationTests
    {
        /// <summary>
        /// Verifies scoped targets and interceptor dependencies use the resolving scope and dispose once
        /// </summary>
        [Test]
        public void Given_ScopedProxy_When_ResolvedAcrossScopes_Should_IsolateTargetsAndDisposeOnce()
        {
            var services = CreateServices(ServiceLifetime.Scoped);
            TrackedService target;
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true
            }))
            {
                using (var first = provider.CreateScope())
                {
                    using (var second = provider.CreateScope())
                    {
                        var proxy = first.ServiceProvider.GetRequiredService<ITrackedService>();
                        target = provider.GetRequiredService<CallRecorder>().Targets[0];
                        Assert.That(proxy, Is.SameAs(first.ServiceProvider.GetRequiredService<ITrackedService>()));
                        Assert.That(proxy, Is.Not.SameAs(second.ServiceProvider.GetRequiredService<ITrackedService>()));
                        Assert.That(proxy.GetMarker(), Is.SameAs(first.ServiceProvider.GetRequiredService<ScopeMarker>()));
                        var calls = provider.GetRequiredService<CallRecorder>();
                        Assert.That(calls.Marker, Is.SameAs(first.ServiceProvider.GetRequiredService<ScopeMarker>()));
                        Assert.That(calls.AttributeName, Is.EqualTo("interface"));
                        Assert.That(calls.Before, Is.EqualTo(1));
                        Assert.That(calls.After, Is.EqualTo(1));
                    }
                }
                Assert.That(target.DisposeCount, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies transient proxies wrap distinct targets while sharing scoped dependencies
        /// </summary>
        [Test]
        public void Given_TransientProxy_When_ResolvedTwice_Should_CreateDistinctTargets()
        {
            using (var provider = CreateServices(ServiceLifetime.Transient).BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var first = scope.ServiceProvider.GetRequiredService<ITrackedService>();
                    var second = scope.ServiceProvider.GetRequiredService<ITrackedService>();
                    Assert.That(first, Is.Not.SameAs(second));
                    Assert.That(first.GetId(), Is.Not.EqualTo(second.GetId()));
                    Assert.That(first.GetMarker(), Is.SameAs(second.GetMarker()));
                }
            }
        }

        /// <summary>
        /// Verifies a singleton proxy and target are reused across scopes
        /// </summary>
        [Test]
        public void Given_SingletonProxy_When_ResolvedAcrossScopes_Should_ReuseTarget()
        {
            var services = CreateServices(ServiceLifetime.Singleton);
            services.AddSingleton<ScopeMarker>();
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true
            }))
            {
                using (var scope = provider.CreateScope())
                {
                    var proxy = provider.GetRequiredService<ITrackedService>();
                    Assert.That(proxy, Is.SameAs(scope.ServiceProvider.GetRequiredService<ITrackedService>()));
                    Assert.That(proxy.GetMarker(), Is.SameAs(provider.GetRequiredService<ScopeMarker>()));
                }
            }
        }

        /// <summary>
        /// Verifies implementation metadata takes precedence without duplicate interceptor calls
        /// </summary>
        [Test]
        public void Given_DuplicateAttribute_When_Invoked_Should_UseImplementationOnce()
        {
            using (var provider = CreateServices(ServiceLifetime.Transient).BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITrackedService>().ImplementationWins();
                    var calls = provider.GetRequiredService<CallRecorder>();
                    Assert.That(calls.Before, Is.EqualTo(1));
                    Assert.That(calls.After, Is.EqualTo(1));
                    Assert.That(calls.AttributeName, Is.EqualTo("implementation"));
                }
            }
        }

        /// <summary>
        /// Verifies an interface attribute intercepts a task-returning method
        /// </summary>
        /// <returns>Task completing after the intercepted operation and assertions</returns>
        [Test]
        public async Task Given_InterfaceAttribute_When_AsyncMethodInvoked_Should_InterceptCompletion()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices(ServiceLifetime.Transient).BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var result = await scope.ServiceProvider.GetRequiredService<ITrackedService>().GetValueAsync();
                    Assert.That(result, Is.EqualTo(42));
                    Assert.That(provider.GetRequiredService<CallRecorder>().After, Is.EqualTo(1));
                }
            }
        }

        /// <summary>
        /// Configures a proxy before its dependencies to verify deferred service resolution
        /// </summary>
        /// <param name="lifetime">Lifetime assigned to the target and proxy</param>
        /// <returns>Services configured for a registration regression test</returns>
        private static ServiceCollection CreateServices(ServiceLifetime lifetime)
        {
            var services = new ServiceCollection();
            services.EnableSimpleProxy(options => options.AddInterceptor<TrackAttribute, TrackInterceptor>());

            if (lifetime == ServiceLifetime.Scoped)
            {
                services.AddScopedWithProxy<ITrackedService, TrackedService>();
            }
            else if (lifetime == ServiceLifetime.Singleton)
            {
                services.AddSingletonWithProxy<ITrackedService, TrackedService>();
            }
            else
            {
                services.AddTransientWithProxy<ITrackedService, TrackedService>();
            }

            // Dependencies registered after the proxy must be available at resolution time
            services.AddScoped<ScopeMarker>();
            services.AddSingleton<CallRecorder>();
            return services;
        }
    }
}
