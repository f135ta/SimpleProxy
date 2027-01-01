namespace SimpleProxy.Tests.Generation
{
    using Aop;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using SimpleProxy;
    using System;

    /// <summary>
    /// Verifies source-discovered factories through the public proxy creation API
    /// </summary>
    public sealed class GeneratedFactoryTests
    {
        /// <summary>
        /// Verifies attributed interfaces register their constructor during assembly initialization
        /// </summary>
        [Test]
        public void Given_AttributedContract_When_PublicFactoryUsed_Should_CreateGeneratedAspectProxy()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var proxy = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), services, new SimpleProxyConfiguration());
                Assert.That(proxy.Echo(5), Is.EqualTo(5));
                Assert.That(proxy.GetType().Assembly, Is.EqualTo(typeof(GeneratedFactoryTests).Assembly));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies closed internal generic interfaces need no annotation or named generated class
        /// </summary>
        [Test]
        public void Given_UnannotatedClosedContract_When_PublicFactoryUsed_Should_DiscoverAndGenerateProxy()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<IncrementAspect>();
                var target = new IntegerTarget();
                var proxy = Proxy.Create<IAutomaticAopContract<int>>(target, services, configuration);
                Assert.That(proxy.Echo(5), Is.EqualTo(6));
                Assert.That(proxy.GetType().Assembly, Is.EqualTo(typeof(GeneratedFactoryTests).Assembly));
                proxy.Dispose();
                Assert.That(target.DisposeCount, Is.Zero);
                Assert.Throws<ObjectDisposedException>(() => proxy.Echo(5));
                var second = Proxy.Create<IAutomaticAopContract<int>>(new IntegerTarget(), services, configuration);
                Assert.That(second.Echo(9), Is.EqualTo(10));
                second.Dispose();
            }
        }

        /// <summary>
        /// Verifies unresolved generic helpers fail explicitly rather than bypassing interception
        /// </summary>
        [Test]
        public void Given_MissingConcreteRoot_When_GenericHelperCreatesProxy_Should_ExplainGenerationRequirement()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                var failure = Assert.Throws<InvalidOperationException>(() => _ = CreateWithoutRoot<IMissingAopContract>(new MissingTarget(), services));
                Assert.That(failure!.Message, Does.Contain("No generated proxy is registered"));
                Assert.That(failure.Message, Does.Contain("GenerateProxy"));
            }
        }

        /// <summary>
        /// Calls the factory without supplying a concrete root visible to the generator
        /// </summary>
        /// <typeparam name="T">Unresolved contract type</typeparam>
        /// <param name="target">Unproxied target</param>
        /// <param name="services">Aspect dependency provider</param>
        /// <returns>Generated proxy when another root exists</returns>
        // Only the missing-registration exception is observed by this test
        // ReSharper disable once UnusedMethodReturnValue.Local
        private static T CreateWithoutRoot<T>(T target, IServiceProvider services) where T : class => Proxy.Create(target, services, new SimpleProxyConfiguration());

        /// <summary>
        /// Supplies a generic interface target
        /// </summary>
        private sealed class IntegerTarget : IAutomaticAopContract<int>
        {
            /// <summary>
            /// Gets disposal calls received by the borrowed target
            /// </summary>
            public int DisposeCount { get; private set; }

            /// <inheritdoc/>
            public int Echo(int value) => value;

            /// <inheritdoc/>
            public void Dispose()
            {
                this.DisposeCount++;
            }
        }

        /// <summary>
        /// Supplies an intentionally unrooted target
        /// </summary>
        private sealed class MissingTarget : IMissingAopContract
        {
            /// <inheritdoc/>
            public void Execute()
            {
            }
        }

        /// <summary>
        /// Verifies automatic factories bind real aspects
        /// </summary>
        private sealed class IncrementAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                invocation.SetParameterValue(0, invocation.GetParameterValue<int>(0) + 1);
            }
        }
    }
}
