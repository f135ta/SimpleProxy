namespace SimpleProxy.Tests.Plans
{
    using Aop;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies compact activation slots across inherited operations and independent roots
    /// </summary>
    public sealed class CompactPlanTests
    {
        /// <summary>
        /// Verifies unused registrations are never activated and used instances are shared only within each proxy
        /// </summary>
        /// <param name="subsetFirst">Whether the smaller root initializes shared method metadata first</param>
        /// <returns>Completion after every generated operation has run</returns>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_MixedContractLayouts_When_AllOperationsRun_Should_IsolateSlotsAndReuseInstances(bool subsetFirst)
        {
            var state = new State();
            var configuration = new SimpleProxyConfiguration()
                .AddAspect<UnusedAttribute<int>, UnusedAspect<int>>()
                .AddAspect<UnusedAttribute<string>, UnusedAspect<string>>()
                .AddAspect<AopOffsetAttribute, SelectedAspect>()
                .AddGlobalAspect<TransformAspect>();
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                ICompactPlanSubset subset;
                ICompactPlanService full;

                if (subsetFirst)
                {
                    subset = Proxy.Create<ICompactPlanSubset>(new Target(), services, configuration);
                    full = Proxy.Create<ICompactPlanService>(new Target(), services, configuration);
                }
                else
                {
                    full = Proxy.Create<ICompactPlanService>(new Target(), services, configuration);
                    subset = Proxy.Create<ICompactPlanSubset>(new Target(), services, configuration);
                }

                using ((IDisposable)full)
                {
                    using ((IDisposable)subset)
                    {
                        Assert.That(full.First(10), Is.EqualTo(11));
                        Assert.That(full.Second(20), Is.EqualTo(21));
                        Assert.That(await full.ThirdAsync(30), Is.EqualTo(31));
                        Assert.That(await full.FourthAsync(40), Is.EqualTo(41));
                        Assert.That(subset.First(50), Is.EqualTo(51));
                        Assert.That(state.Activations, Is.EqualTo(2));
                        Assert.That(state.Calls, Is.EqualTo(3));
                        Assert.That(state.Annotations, Is.EqualTo(4));
                    }
                }
            }
        }

        /// <summary>
        /// Verifies concurrent first construction cannot mix proxy activation state
        /// </summary>
        /// <returns>Completion after concurrently created proxies execute all boundaries</returns>
        [Test]
        public async Task Given_ColdSharedLayout_When_ProxiesConstructConcurrently_Should_KeepIndependentAspectState()
        {
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<SequenceAspect>();
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var tasks = new Task[32];
                for (var index = 0; index < tasks.Length; index++)
                {
                    tasks[index] = Task.Run(async () =>
                    {
                        // All worker tasks finish before the provider leaves its enclosing resource scope
                        // ReSharper disable once AccessToDisposedClosure
                        var proxy = Proxy.Create<ICompactPlanService>(new Target(), services, configuration);
                        using ((IDisposable)proxy)
                        {
                            Assert.That(proxy.First(0), Is.EqualTo(1));
                            Assert.That(proxy.Second(0), Is.EqualTo(2));
                            Assert.That(await proxy.ThirdAsync(0), Is.EqualTo(3));
                            Assert.That(await proxy.FourthAsync(0), Is.EqualTo(4));
                        }
                    });
                }

                await Task.WhenAll(tasks);
            }
        }

        /// <summary>
        /// Verifies dense storage grows safely as stateful selection discovers new aspect types on later methods
        /// </summary>
        /// <returns>Completion after every progressively selected aspect has executed</returns>
        [Test]
        public async Task Given_PerMethodConventions_When_NewSlotsAppearLater_Should_PreserveAllAspectInstances()
        {
            var state = new State();
            var configuration = new SimpleProxyConfiguration()
                .AddGlobalAspect<CountingAspect<int>>(site => site.Name == nameof(ICompactPlanService.First))
                .AddGlobalAspect<CountingAspect<long>>(site => site.Name == nameof(ICompactPlanService.Second))
                .AddGlobalAspect<CountingAspect<string>>(site => site.Name == nameof(ICompactPlanService.ThirdAsync));
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var proxy = Proxy.Create<ICompactPlanService>(new Target(), services, configuration);
                using ((IDisposable)proxy)
                {
                    Assert.That(proxy.First(10), Is.EqualTo(11));
                    Assert.That(proxy.Second(20), Is.EqualTo(21));
                    Assert.That(await proxy.ThirdAsync(30), Is.EqualTo(31));
                    Assert.That(await proxy.FourthAsync(40), Is.EqualTo(40));
                    Assert.That(proxy.First(50), Is.EqualTo(51));
                    Assert.That(state.Activations, Is.EqualTo(3));
                    Assert.That(state.Calls, Is.EqualTo(4));
                }
            }
        }

        /// <summary>
        /// Returns input values through all supported completion forms
        /// </summary>
        private sealed class Target : ICompactPlanService
        {
            /// <inheritdoc/>
            public int First(int value) => value;

            /// <inheritdoc/>
            public int Second(int value) => value;

            /// <inheritdoc/>
            public Task<int> ThirdAsync(int value) => Task.FromResult(value);

            /// <inheritdoc/>
            public ValueTask<int> FourthAsync(int value) => new ValueTask<int>(value);
        }

        /// <summary>
        /// Records only scalar activation and annotation observations
        /// </summary>
        private sealed class State
        {
            internal int Activations;
            internal int Calls;
            internal int Annotations;
        }

        /// <summary>
        /// Records a single activation across multiple selected methods
        /// </summary>
        private sealed class SelectedAspect : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Records activation separately from each invocation
            /// </summary>
            /// <param name="state">Provider-local counters</param>
            public SelectedAspect(State state)
            {
                this.State = state;
                state.Activations++;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Calls++;
                this.State.Annotations += ((AopOffsetAttribute)invocation.GetOwningAttribute()!).Offset;
            }
        }

        /// <summary>
        /// Applies a result policy independently of annotation selection
        /// </summary>
        private sealed class TransformAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                var value = ArgumentValue.Cast<TResult, int>(invocation.Result) + 1;
                invocation.Result = ArgumentValue.Cast<int, TResult>(value);
            }
        }

        /// <summary>
        /// Exposes accidental aspect sharing across proxies as an incorrect result sequence
        /// </summary>
        private sealed class SequenceAspect : MethodAspect
        {
            private int Count;

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                var value = ++this.Count;
                invocation.Result = ArgumentValue.Cast<int, TResult>(value);
            }
        }

        /// <summary>
        /// Counts activation and execution separately for progressively selected aspect types
        /// </summary>
        /// <typeparam name="T">Distinct aspect activation discriminator</typeparam>
        private sealed class CountingAspect<T> : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Records each independently activated aspect type
            /// </summary>
            /// <param name="state">Per-test counters</param>
            public CountingAspect(State state)
            {
                this.State = state;
                state.Activations++;
            }

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Calls++;
                var value = ArgumentValue.Cast<TResult, int>(invocation.Result) + 1;
                invocation.Result = ArgumentValue.Cast<int, TResult>(value);
            }
        }

        /// <summary>
        /// Defines a mapping that no operation selects
        /// </summary>
        /// <typeparam name="T">Distinct unused registration discriminator</typeparam>
        [AttributeUsage(AttributeTargets.Method)]
        // This type is only a registration discriminator and must never be instantiated
        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class UnusedAttribute<T> : Attribute
        {
        }

        /// <summary>
        /// Fails if a compact layout activates an unselected mapping
        /// </summary>
        /// <typeparam name="T">Distinct unused registration discriminator</typeparam>
        private sealed class UnusedAspect<T> : MethodAspect
        {
            /// <summary>
            /// Rejects activation of an unrelated registration
            /// </summary>
            public UnusedAspect()
            {
                throw new InvalidOperationException("Unselected aspect was activated");
            }
        }
    }
}
