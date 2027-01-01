#nullable enable
namespace SimpleProxy.Tests.Plans
{
    using Aop;
    using Configuration;
    using Core.Aop;
    using Core.Aop.Interfaces;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies shared immutable plans preserve proxy-local service and lifecycle state
    /// </summary>
    public sealed class SharedPlanTests
    {
        /// <summary>
        /// Verifies sharing a plan does not share resolved services across providers
        /// </summary>
        [Test]
        public void Given_SharedConfiguration_When_ProvidersCreateProxies_Should_SharePlansAndIsolateAspects()
        {
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<RecordingAspect>();
            var firstState = new State();
            var secondState = new State();
            using (var firstProvider = new ServiceCollection().AddSingleton(firstState).BuildServiceProvider())
            {
                using (var secondProvider = new ServiceCollection().AddSingleton(secondState).BuildServiceProvider())
                {
                    var first = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), firstProvider, configuration);
                    var second = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), secondProvider, configuration);
                    using ((IDisposable)first)
                    {
                        using ((IDisposable)second)
                        {
                            var firstPlan = ((AspectScope)first).GetPlan(0);
                            var secondPlan = ((AspectScope)second).GetPlan(0);
                            Assert.That(firstPlan, Is.SameAs(secondPlan));
                            Assert.That(first.Echo(3), Is.EqualTo(3));
                            Assert.That(firstState.Calls, Is.EqualTo(1));
                            Assert.That(secondState.Calls, Is.Zero);
                            Assert.That(second.Echo(4), Is.EqualTo(4));
                            Assert.That(secondState.Calls, Is.EqualTo(1));
                            Assert.That(firstState.Provider, Is.SameAs(firstProvider));
                            Assert.That(secondState.Provider, Is.SameAs(secondProvider));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Verifies plan reuse detects the actual observer or awaited aspect returned by each provider
        /// </summary>
        /// <param name="asynchronous">Whether the derived aspect requires awaited hooks</param>
        /// <param name="derivedFirst">Whether the derived aspect initializes the shared metadata first</param>
        /// <returns>Completion after the actual aspect capabilities are exercised</returns>
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task Given_DifferentResolvedAspectTypes_When_PlanReused_Should_SelectActualCapabilities(bool asynchronous, bool derivedFirst)
        {
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<RecordingAspect>();
            var firstState = new State();
            var secondState = new State();
            RecordingAspect derived = asynchronous ? new AwaitedAspect(derivedFirst ? firstState : secondState) : new ObserverAspect(derivedFirst ? firstState : secondState);
            RecordingAspect plain = new RecordingAspect(derivedFirst ? secondState : firstState);
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var firstProvider = new ServiceCollection().AddSingleton(derivedFirst ? derived : plain).BuildServiceProvider())
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            {
                using (var secondProvider = new ServiceCollection().AddSingleton(derivedFirst ? plain : derived).BuildServiceProvider())
                {
                    var first = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), firstProvider, configuration);
                    var second = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), secondProvider, configuration);
                    using ((IDisposable)first)
                    {
                        using ((IDisposable)second)
                        {
                            var plainProxy = derivedFirst ? second : first;
                            var derivedProxy = derivedFirst ? first : second;
                            var derivedState = derivedFirst ? firstState : secondState;
                            Assert.That(await plainProxy.CompletedAsync(1), Is.EqualTo(1234));

                            if (asynchronous)
                            {
                                var pending = derivedProxy.CompletedAsync(1);
                                Assert.That(pending.IsCompleted, Is.False);
                                derivedState.Entry.SetResult();
                                Assert.That(await pending, Is.EqualTo(1234));
                            }
                            else
                            {
                                Assert.That(derivedProxy.Echo(7), Is.EqualTo(7));
                                Assert.That(derivedState.Observed, Is.EqualTo(1));
                            }

                            Assert.That(firstState.Validations, Is.GreaterThan(0));
                            Assert.That(secondState.Validations, Is.GreaterThan(0));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Verifies arbitrary convention closures retain their existing per-proxy selection behavior
        /// </summary>
        [Test]
        public void Given_StatefulConvention_When_SelectionChanges_Should_ReevaluateForEachProxy()
        {
            var selected = false;
            // Changing this captured value verifies that conventions are reevaluated for each proxy
            // ReSharper disable once AccessToModifiedClosure
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<RecordingAspect>(_ => selected);
            var state = new State();
            using (var provider = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var first = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), provider, configuration);
                selected = true;
                var second = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), provider, configuration);
                using ((IDisposable)first)
                {
                    using ((IDisposable)second)
                    {
                        first.Echo(1);
                        Assert.That(state.Calls, Is.Zero);
                        second.Echo(1);
                        Assert.That(state.Calls, Is.EqualTo(1));
                    }
                }
            }
        }

        /// <summary>
        /// Verifies the first cached plan cannot retain its initializing proxy or untracked aspect
        /// </summary>
        [Test]
        public void Given_FirstSharedPlan_When_ProxyReleased_Should_NotRetainProxyOrAspect()
        {
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<RecordingAspect>();
            var state = new State();
            using (var provider = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var reference = CreateFirstProxy(provider, configuration);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Assert.That(reference.IsAlive, Is.False);
                Assert.That(state.LastAspect!.IsAlive, Is.False);
                GC.KeepAlive(configuration);
                GC.KeepAlive(provider);
            }
        }

        /// <summary>
        /// Verifies later predicates can observe validation performed for an earlier operation
        /// </summary>
        [Test]
        public void Given_StatefulSelection_When_ValidationChangesSelection_Should_PreserveOperationOrder()
        {
            var state = new State();
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<RecordingAspect>(_ => state.Validations == 0);
            using (var provider = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var proxy = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), provider, configuration);
                using ((IDisposable)proxy)
                {
                    Assert.That(state.Validations, Is.EqualTo(1));
                    Assert.That(proxy.Echo(1), Is.EqualTo(1));
                    Assert.That(proxy.Annotated(2), Is.EqualTo(2));
                    Assert.That(state.Calls, Is.EqualTo(1));
                }
            }
        }

        /// <summary>
        /// Separates the first proxy's local lifetime from retained-metadata collection assertions
        /// </summary>
        /// <param name="provider">Provider remaining alive during collection</param>
        /// <param name="configuration">Configuration retaining the shared metadata</param>
        /// <returns>Weak observation of the released proxy</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateFirstProxy(IServiceProvider provider, SimpleProxyConfiguration configuration)
        {
            var proxy = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), provider, configuration);
            using ((IDisposable)proxy)
            {
                proxy.Echo(1);
                return new WeakReference(proxy);
            }
        }

        /// <summary>
        /// Records only scalar observations and a weak aspect reference
        /// </summary>
        private sealed class State
        {
            internal int Calls;
            internal int Observed;
            internal int Validations;
            internal IServiceProvider? Provider;
            internal WeakReference? LastAspect;
            internal readonly TaskCompletionSource Entry = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        /// <summary>
        /// Records activation and execution without retaining a proxy
        /// </summary>
        private class RecordingAspect : MethodAspect
        {
            protected readonly State State;

            /// <summary>
            /// Initializes independently resolved test observations
            /// </summary>
            /// <param name="state">Provider-local observations</param>
            public RecordingAspect(State state)
            {
                this.State = state;
                state.LastAspect = new WeakReference(this);
            }

            /// <inheritdoc/>
            public override void Validate(MethodSite site)
            {
                this.State.Validations++;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Calls++;
                this.State.Provider = invocation.GetServiceProvider();
            }
        }

        /// <summary>
        /// Adds successful-target observation to a registration whose declared base lacks it
        /// </summary>
        private sealed class ObserverAspect : RecordingAspect, ITargetResultObserver
        {
            /// <summary>
            /// Initializes provider-local target observation
            /// </summary>
            /// <param name="state">Provider-local observations</param>
            public ObserverAspect(State state) : base(state)
            {
            }

            /// <inheritdoc/>
            public void TargetCompleted<TArguments, TResult>(in InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
            {
                this.State.Observed++;
            }
        }

        /// <summary>
        /// Adds actual awaited behavior to a registration declared as a synchronous base
        /// </summary>
        private sealed class AwaitedAspect : RecordingAspect, IAsyncMethodAspect
        {
            /// <summary>
            /// Initializes provider-local awaited behavior
            /// </summary>
            /// <param name="state">Provider-local observations</param>
            public AwaitedAspect(State state) : base(state)
            {
            }

            /// <inheritdoc/>
            public bool RequiresAsynchronousOperation => false;

            /// <inheritdoc/>
            public async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
            {
                this.State.Calls++;
                await this.State.Entry.Task.ConfigureAwait(false);
            }

            /// <inheritdoc/>
            public ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments => ValueTask.CompletedTask;

            /// <inheritdoc/>
            public ValueTask OnExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments => ValueTask.CompletedTask;

            /// <inheritdoc/>
            public ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments => ValueTask.CompletedTask;
        }
    }
}
