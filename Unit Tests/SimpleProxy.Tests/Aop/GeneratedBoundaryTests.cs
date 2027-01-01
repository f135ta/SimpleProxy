namespace SimpleProxy.Tests.Aop
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies boundaries retained from the original repository and external contract compatibility
    /// </summary>
    public sealed class GeneratedBoundaryTests
    {
        /// <summary>
        /// Verifies source generation can wrap a boxed value implementing a framework-owned interface
        /// </summary>
        [Test]
        public void Given_BoxedFrameworkTarget_When_Proxied_Should_DispatchTypedInterface()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var proxy = Proxy.Create<IComparable<int>>(42, services, new SimpleProxyConfiguration());
                Assert.That(proxy.CompareTo(41), Is.GreaterThan(0));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies direct self-calls stay inside the target and do not cross the proxy boundary again
        /// </summary>
        [Test]
        public void Given_TargetSelfCall_When_OuterCalled_Should_InterceptOnlyExternalBoundary()
        {
            var state = new BoundaryState();
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<BoundaryAspect>();
                var proxy = Proxy.Create<IBoundaryContract>(new BoundaryTarget(state), services, configuration);
                Assert.That(proxy.Outer(5), Is.EqualTo(6));
                Assert.That(state.Entries, Is.EqualTo(1));
                Assert.That(state.Cleanups, Is.EqualTo(1));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies a synchronous failure from a task-shaped target becomes the same observed task failure
        /// </summary>
        /// <returns>Completion after failure identity and cleanup assertions</returns>
        [Test]
        public async Task Given_TargetThrowsBeforeTask_When_Called_Should_PreserveFailureAndCleanup()
        {
            var state = new BoundaryState();
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<BoundaryAspect>();
                var proxy = Proxy.Create<IBoundaryContract>(new BoundaryTarget(state), services, configuration);
                var pending = proxy.ThrowBeforeTaskAsync();
                try
                {
                    await pending;
                    Assert.Fail("Target failure was lost");
                }
                catch (InvalidOperationException failure)
                {
                    Assert.That(failure, Is.SameAs(state.Failure));
                }

                Assert.That(pending.IsFaulted, Is.True);
                Assert.That(state.Cleanups, Is.EqualTo(1));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies concurrent creation uses one statically generated type with independent proxy state
        /// </summary>
        [Test]
        public void Given_ConcurrentProxyCreation_When_Called_Should_ReuseGeneratedTypeAndIsolateScopes()
        {
            var state = new BoundaryState();
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<BoundaryAspect>();
                var proxies = new ConcurrentBag<IBoundaryContract>();
                Parallel.For(0, 32, value =>
                {
                    // Parallel.For joins all workers before the provider leaves its resource scope
                    // ReSharper disable once AccessToDisposedClosure
                    var proxy = Proxy.Create<IBoundaryContract>(new BoundaryTarget(state), services, configuration);
                    Assert.That(proxy.Inner(value), Is.EqualTo(value + 1));
                    proxies.Add(proxy);
                });
                Assert.That(proxies.Select(proxy => proxy.GetType()).Distinct().Count(), Is.EqualTo(1));
                Assert.That(state.Entries, Is.EqualTo(32));
                Assert.That(state.Cleanups, Is.EqualTo(32));
                foreach (var proxy in proxies)
                {
                    ((IDisposable)proxy).Dispose();
                }
            }
        }

        /// <summary>
        /// Holds thread-safe boundary observations without per-invocation aspect fields
        /// </summary>
        private sealed class BoundaryState
        {
            public int Entries;
            public int Cleanups;
            public readonly Exception Failure = new InvalidOperationException("Failure before target task");
        }

        /// <summary>
        /// Records entry and cleanup without retaining invocation state
        /// </summary>
        private sealed class BoundaryAspect : MethodAspect
        {
            private readonly BoundaryState State;

            /// <summary>
            /// Initializes shared thread-safe observations
            /// </summary>
            /// <param name="state">Boundary observations</param>
            public BoundaryAspect(BoundaryState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                Interlocked.Increment(ref this.State.Entries);
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                Interlocked.Increment(ref this.State.Cleanups);
            }
        }

        /// <summary>
        /// Exposes direct self-calls and synchronous target failure
        /// </summary>
        private sealed class BoundaryTarget : IBoundaryContract
        {
            private readonly BoundaryState State;

            /// <summary>
            /// Initializes the original failure identity
            /// </summary>
            /// <param name="state">Boundary observations</param>
            public BoundaryTarget(BoundaryState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public int Outer(int value) => this.Inner(value);

            /// <inheritdoc/>
            public int Inner(int value) => value + 1;

            /// <inheritdoc/>
            public Task<int> ThrowBeforeTaskAsync() => throw this.State.Failure;
        }
    }
}
