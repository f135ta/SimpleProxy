namespace SimpleProxy.Tests.UnitOfWork
{
    using System;
    using Extensions;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using SimpleProxy.UnitOfWork.Interfaces;
    using SimpleProxy.UnitOfWork;

    /// <summary>
    /// Verifies registered context ownership and save behavior without a third-party unit-of-work package
    /// </summary>
    [TestFixture]
    public class UnitOfWorkTests
    {
        /// <summary>
        /// Verifies the interceptor uses the registered scoped context and saves only when requested
        /// </summary>
        [Test]
        public void Given_RegisteredContext_When_Intercepted_Should_ReuseScopeAndHonorSaveOption()
        {
            RecordingDbContext context;

            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    context = scope.ServiceProvider.GetRequiredService<RecordingDbContext>();
                    var service = scope.ServiceProvider.GetRequiredService<IContextService>();
                    Assert.That(service.Read(null), Is.SameAs(context));
                    Assert.That(context.SaveCount, Is.Zero);
                    Assert.That(service.Save(null), Is.SameAs(context));
                    Assert.That(context.SaveCount, Is.EqualTo(1));
                    Assert.That(context.DisposeCount, Is.Zero);
                }

                Assert.That(context.DisposeCount, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies caller-supplied contexts are used without being disposed by interception
        /// </summary>
        [Test]
        public void Given_CallerContext_When_Intercepted_Should_PreserveCallerOwnership()
        {
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    using (var supplied = new RecordingDbContext(new DbContextOptionsBuilder<RecordingDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options))
                    {
                        var result = scope.ServiceProvider.GetRequiredService<IContextService>().Save(supplied);
                        Assert.That(result, Is.SameAs(supplied));
                        Assert.That(supplied.SaveCount, Is.EqualTo(1));
                        Assert.That(supplied.DisposeCount, Is.Zero);
                    }
                }
            }
        }

        /// <summary>
        /// Verifies failed target calls do not invoke the success save callback
        /// </summary>
        [Test]
        public void Given_FailedTarget_When_Intercepted_Should_PropagateFailureWithoutSaving()
        {
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IContextService>();
                    Assert.Throws<InvalidOperationException>(() => service.Fail(null));
                    Assert.That(scope.ServiceProvider.GetRequiredService<RecordingDbContext>().SaveCount, Is.Zero);
                }
            }
        }

        /// <summary>
        /// Verifies missing context parameters are rejected before the target method executes
        /// </summary>
        [Test]
        public void Given_MissingContextParameter_When_Intercepted_Should_ReportConfigurationError()
        {
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IContextService>();
                    var exception = Assert.Throws<InvalidOperationException>(service.MissingContext) ?? throw new AssertionException("A missing context must be rejected");
                    Assert.That(exception.Message, Does.Contain("must accept the DbContext type"));
                }
            }
        }

        /// <summary>
        /// Verifies the runtime context factory rejects non-context types
        /// </summary>
        [Test]
        public void Given_InvalidContextType_When_Resolved_Should_RejectType()
        {
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var factory = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>();
                    Assert.Throws<ArgumentException>(() => factory.Create(typeof(string)));
                    Assert.That(factory.Create<RecordingDbContext>(), Is.SameAs(scope.ServiceProvider.GetRequiredService<RecordingDbContext>()));
                }
            }
        }

        /// <summary>
        /// Configures an isolated in-memory context and proxied context service
        /// </summary>
        /// <returns>Service registrations for one unit-of-work test</returns>
        private static ServiceCollection CreateServices()
        {
            var services = new ServiceCollection();
            services.AddDbContext<RecordingDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.EnableSimpleProxy(options => options.AddInterceptor<UnitOfWorkAttribute, UnitOfWorkInterceptor>());
            services.AddScopedWithProxy<IContextService, ContextService>();
            return services;
        }
    }
}
