#nullable enable
namespace SimpleProxy.Tests.Caching
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using SimpleProxy.Caching;

    /// <summary>
    /// Exercises shared misses, cancellation and invalidation using explicitly controlled target completion
    /// </summary>
    public sealed class CacheControlTests
    {
        /// <summary>
        /// Shares one target result while retaining each caller's result hooks
        /// </summary>
        /// <param name="valueTask">Whether callers use ValueTask results</param>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_ConcurrentMisses_When_SharingEnabled_Should_RunOneTargetWithIndependentHooks(bool valueTask)
        {
            using (var provider = CreateProvider(true))
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var calls = Enumerable.Range(0, 8).Select(_ => valueTask ? proxy.ReadValueAsync(1).AsTask() : proxy.ReadAsync(1, CancellationToken.None)).ToArray();
                Assert.That(state.Calls, Is.EqualTo(1));
                state.Take().SetResult(21);
                var results = await Task.WhenAll(calls).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(results, Is.All.EqualTo(22));
                Assert.That(state.Completions, Is.EqualTo(8));
                var cached = valueTask ? await proxy.ReadValueAsync(1) : await proxy.ReadAsync(1, CancellationToken.None);
                Assert.That(cached, Is.EqualTo(22));
                Assert.That(state.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Detaches old in-flight storage so an invalidated completion cannot replace the new cached value
        /// </summary>
        [Test]
        public async Task Given_InFlightWork_When_Invalidated_Should_KeepNewCacheIndependent()
        {
            using (var provider = CreateProvider())
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var old = proxy.ReadAsync(1, CancellationToken.None);
                var waiter = proxy.ReadAsync(1, CancellationToken.None);
                var oldGate = state.Take();
                CacheInterceptor.Invalidate(proxy, typeof(IContract).GetMethod(nameof(IContract.ReadAsync))!);
                var fresh = proxy.ReadAsync(1, CancellationToken.None);
                var newGate = state.Take();
                newGate.SetResult(2);
                Assert.That(await fresh.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(2));
                oldGate.SetResult(1);
                Assert.That(await old.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(1));
                Assert.That(await waiter.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(1));
                Assert.That(await proxy.ReadAsync(1, CancellationToken.None), Is.EqualTo(2));
                CacheInterceptor.Invalidate(proxy);
                var invalidated = proxy.ReadAsync(1, CancellationToken.None);
                state.Take().SetResult(3);
                Assert.That(await invalidated.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(3));
                Assert.That(state.Calls, Is.EqualTo(3));
            }
        }

        /// <summary>
        /// Cancels a waiter without cancelling or duplicating its producer's target execution
        /// </summary>
        [Test]
        public async Task Given_CancelledWaiter_When_ProducerCompletes_Should_RetainSuccessfulResult()
        {
            using (var provider = CreateProvider())
            using (var cancellation = new CancellationTokenSource())
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var producer = proxy.ReadAsync(1, CancellationToken.None);
                var waiter = proxy.ReadAsync(1, cancellation.Token);
                cancellation.Cancel();
                var failure = await Assert.CatchAsync<OperationCanceledException>(async () => { await waiter.WaitAsync(TimeSpan.FromSeconds(5)); });
                Assert.That(failure!.CancellationToken, Is.EqualTo(cancellation.Token));
                Assert.That(producer.IsCompleted, Is.False);
                state.Take().SetResult(4);
                Assert.That(await producer.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(4));
                Assert.That(await proxy.ReadAsync(1, CancellationToken.None), Is.EqualTo(4));
                Assert.That(state.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Releases every waiter on failure and permits a new producer for a subsequent attempt
        /// </summary>
        /// <param name="translate">Whether each caller translates the shared primary failure</param>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_FailedProducer_When_Retried_Should_ReleaseWaitersAndRetryTarget(bool translate)
        {
            using (var provider = CreateProvider(translate: translate))
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var producer = proxy.ReadAsync(1, CancellationToken.None);
                var waiter = proxy.ReadAsync(1, CancellationToken.None);
                var expected = new ApplicationException("Expected producer failure");
                state.Take().SetException(expected);
                var producerFailure = await Assert.CatchAsync<Exception>(async () => { await producer.WaitAsync(TimeSpan.FromSeconds(5)); });
                var waiterFailure = await Assert.CatchAsync<Exception>(async () => { await waiter.WaitAsync(TimeSpan.FromSeconds(5)); });

                if (translate)
                {
                    Assert.That(producerFailure, Is.TypeOf<InvalidOperationException>());
                    Assert.That(waiterFailure, Is.TypeOf<InvalidOperationException>());
                    Assert.That(producerFailure!.InnerException, Is.SameAs(expected));
                    Assert.That(waiterFailure!.InnerException, Is.SameAs(expected));
                }
                else
                {
                    Assert.That(producerFailure, Is.SameAs(expected));
                    Assert.That(waiterFailure, Is.SameAs(expected));
                }
                var retry = proxy.ReadAsync(1, CancellationToken.None);
                state.Take().SetResult(7);
                Assert.That(await retry.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(7));
                Assert.That(state.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Propagates producer cancellation to waiters and releases the key for a later successful call
        /// </summary>
        [Test]
        public async Task Given_CancelledProducer_When_Retried_Should_ReleaseSharedKey()
        {
            using (var provider = CreateProvider())
            using (var cancellation = new CancellationTokenSource())
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var producer = proxy.ReadAsync(1, cancellation.Token);
                var waiter = proxy.ReadAsync(1, CancellationToken.None);
                cancellation.Cancel();
                state.Take().SetCanceled(cancellation.Token);
                var firstFailure = await Assert.CatchAsync<OperationCanceledException>(async () => { await producer.WaitAsync(TimeSpan.FromSeconds(5)); });
                var secondFailure = await Assert.CatchAsync<OperationCanceledException>(async () => { await waiter.WaitAsync(TimeSpan.FromSeconds(5)); });
                Assert.That(firstFailure!.CancellationToken, Is.EqualTo(cancellation.Token));
                Assert.That(secondFailure!.CancellationToken, Is.EqualTo(cancellation.Token));
                var retry = proxy.ReadAsync(1, CancellationToken.None);
                state.Take().SetResult(6);
                Assert.That(await retry.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(6));
                Assert.That(state.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Releases waiting callers when another aspect bypasses the producer without a raw target result
        /// </summary>
        [Test]
        public async Task Given_LaterBypass_When_MissesAreShared_Should_ReleaseWaitersWithoutCachingHookResults()
        {
            using (var provider = CreateProvider(bypass: true))
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var first = proxy.ReadAsync(1, CancellationToken.None);
                var second = proxy.ReadAsync(1, CancellationToken.None);
                Assert.That(state.BypassCalls, Is.EqualTo(1));
                state.BypassGate.SetResult(true);
                Assert.That(await first.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(5));
                Assert.That(await second.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(5));
                Assert.That(state.Calls, Is.Zero);
                Assert.That(state.BypassCalls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Stops retaining additional distinct shared misses after the configured capacity is reached
        /// </summary>
        [Test]
        public async Task Given_FullInFlightCapacity_When_NewKeysArrive_Should_RunThemWithoutRetainingSharedRegistrations()
        {
            using (var provider = CreateProvider())
            {
                var proxy = provider.GetRequiredService<IContract>();
                var state = provider.GetRequiredService<State>();
                var first = proxy.BoundedAsync(1);
                var joined = proxy.BoundedAsync(1);
                var second = proxy.BoundedAsync(2);
                var unshared = proxy.BoundedAsync(2);
                Assert.That(state.Calls, Is.EqualTo(3));
                state.Take().SetResult(1);
                state.Take().SetResult(2);
                state.Take().SetResult(3);
                var results = await Task.WhenAll(first, joined, second, unshared).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(results, Is.EqualTo(new[] { 1, 1, 2, 3 }));
            }
        }

        /// <summary>
        /// Creates isolated target gates and optional per-caller result transformation
        /// </summary>
        /// <param name="transform">Whether each successful call adjusts the shared raw result</param>
        /// <param name="translate">Whether exception hooks translate each caller failure</param>
        /// <param name="bypass">Whether a later awaited hook bypasses target execution</param>
        /// <returns>Caller-owned dependency provider</returns>
        private static ServiceProvider CreateProvider(bool transform = false, bool translate = false, bool bypass = false)
        {
            var services = new ServiceCollection();
            services.AddSingleton(new State
            {
                Transform = transform,
                Translate = translate
            });
            services.EnableSimpleProxy(options =>
            {
                options.AddInterceptor<CacheAttribute, CacheInterceptor>().AddGlobalAspect<CacheInterceptor>().AddGlobalAspect<CompletionAspect>(order: -10);

                if (bypass)
                {
                    options.AddGlobalAspect<BypassAspect>(order: 10);
                }
            });
            services.AddTransientWithProxy<IContract, Target>();
            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Supplies independently keyed asynchronous cache operations
        /// </summary>
        public interface IContract
        {
            /// <summary>
            /// Reads through a shared Task producer
            /// </summary>
            /// <param name="key">Cache key</param>
            /// <param name="cancellationToken">Independent caller cancellation</param>
            /// <returns>Controlled target result</returns>
            [Cache(CoalesceMisses = true)]
            Task<int> ReadAsync(int key, CancellationToken cancellationToken);

            /// <summary>
            /// Reads through a shared ValueTask producer
            /// </summary>
            /// <param name="key">Cache key</param>
            /// <returns>Controlled target result</returns>
            [Cache(CoalesceMisses = true)]
            ValueTask<int> ReadValueAsync(int key);

            /// <summary>
            /// Limits shared distinct misses to one key
            /// </summary>
            /// <param name="key">Cache key</param>
            /// <returns>Controlled target result</returns>
            [Cache(CoalesceMisses = true, MaximumEntries = 1)]
            Task<int> BoundedAsync(int key);
        }

        /// <summary>
        /// Records target calls and exposes explicit completion gates
        /// </summary>
        private sealed class State
        {
            private readonly ConcurrentQueue<TaskCompletionSource<int>> Gates = new();
            internal int Calls;
            internal int Completions;
            internal bool Transform;
            internal bool Translate;
            internal int BypassCalls;
            internal readonly TaskCompletionSource<bool> BypassGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>
            /// Starts one independently controlled target execution
            /// </summary>
            /// <returns>Pending target result</returns>
            internal Task<int> Read()
            {
                Interlocked.Increment(ref this.Calls);
                var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                this.Gates.Enqueue(gate);
                return gate.Task;
            }

            /// <summary>
            /// Gets the next target execution for deterministic completion
            /// </summary>
            /// <returns>Pending target gate</returns>
            internal TaskCompletionSource<int> Take() => this.Gates.TryDequeue(out var gate) ? gate : throw new AssertionException("No target execution was registered");
        }

        /// <summary>
        /// Forwards every target shape to a controlled pending task
        /// </summary>
        private sealed class Target : IContract
        {
            private readonly State State;

            /// <summary>
            /// Captures isolated test gates
            /// </summary>
            /// <param name="state">Target observations</param>
            public Target(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public Task<int> ReadAsync(int key, CancellationToken cancellationToken) => this.State.Read();

            /// <inheritdoc/>
            public ValueTask<int> ReadValueAsync(int key) => new ValueTask<int>(this.State.Read());

            /// <inheritdoc/>
            public Task<int> BoundedAsync(int key) => this.State.Read();
        }

        /// <summary>
        /// Verifies that joining target work does not share caller completion hooks
        /// </summary>
        private sealed class CompletionAspect : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Captures per-caller completion observations
            /// </summary>
            /// <param name="state">Completion observations</param>
            public CompletionAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                Interlocked.Increment(ref this.State.Completions);

                if (this.State.Transform)
                {
                    invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) + 1);
                }
            }

            /// <inheritdoc/>
            public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                if (this.State.Translate)
                {
                    invocation.ReplaceException(new InvalidOperationException("Translated per caller", invocation.Exception));
                }
            }
        }
        /// <summary>
        /// Suspends after the cache claim and then bypasses without producing a raw target result
        /// </summary>
        private sealed class BypassAspect : AsyncMethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Captures the explicit bypass gate
            /// </summary>
            /// <param name="state">Bypass test state</param>
            public BypassAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                Interlocked.Increment(ref this.State.BypassCalls);
                await this.State.BypassGate.Task;
                invocation.Result = ArgumentValue.Cast<int, TResult>(5);
                invocation.BypassInvocation();
            }
        }
    }
}
