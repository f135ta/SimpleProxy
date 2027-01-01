namespace SimpleProxy.Tests.Caching
{
    using SimpleProxy.Caching;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies result-changing aspects apply exactly once on cache misses and hits
    /// </summary>
    public sealed class CacheCompositionTests
    {
        /// <summary>
        /// Verifies result transformations remain consistent for every cache and completion ordering
        /// </summary>
        /// <param name="order">Successful completion ordering</param>
        /// <param name="cacheOrder">Cache entry priority relative to result transformation</param>
        /// <param name="awaited">Whether asynchronous result hooks genuinely suspend</param>
        /// <returns>Completion after all return-shape composition assertions</returns>
        [TestCase(AspectOrder.Nested, -10, false)]
        [TestCase(AspectOrder.Nested, 10, false)]
        [TestCase(AspectOrder.Sequential, -10, false)]
        [TestCase(AspectOrder.Sequential, 10, false)]
        [TestCase(AspectOrder.Nested, -10, true)]
        [TestCase(AspectOrder.Nested, 10, true)]
        [TestCase(AspectOrder.Sequential, -10, true)]
        [TestCase(AspectOrder.Sequential, 10, true)]
        public async Task Given_ResultChangingAspect_When_ResultCached_Should_ApplyTransformationOnce(AspectOrder order, int cacheOrder, bool awaited)
        {
            var state = new TargetState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(configuration =>
            {
                configuration.AddAspect<CacheAttribute, CacheInterceptor>(cacheOrder).WithAspectOrder(order);
                configuration.AddGlobalAspect<Multiplier>(site => !awaited || !site.IsAsynchronous);

                if (awaited)
                {
                    configuration.AddGlobalAspect<AwaitedMultiplier>(site => site.IsAsynchronous);
                }
            });

            services.AddScopedWithProxy<ICacheCompositionContract, Target>();
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<ICacheCompositionContract>();
                    // This workload deliberately exercises synchronous calls alongside asynchronous calls
                    // ReSharper disable once MethodHasAsyncOverload
                    Assert.That(proxy.Read(3), Is.EqualTo(8));
                    // This workload deliberately exercises synchronous calls alongside asynchronous calls
                    // ReSharper disable once MethodHasAsyncOverload
                    Assert.That(proxy.Read(3), Is.EqualTo(8));
                    Assert.That(await proxy.ReadAsync(3), Is.EqualTo(8));
                    Assert.That(await proxy.ReadAsync(3), Is.EqualTo(8));
                    Assert.That(await proxy.ReadValueAsync(3), Is.EqualTo(8));
                    Assert.That(await proxy.ReadValueAsync(3), Is.EqualTo(8));
                    var task = proxy.WaitAsync(3);
                    state.TaskGate.SetResult();
                    Assert.That(await task, Is.EqualTo(8));
                    Assert.That(await proxy.WaitAsync(3), Is.EqualTo(8));
                    var valueTask = proxy.WaitValueAsync(3);
                    state.ValueGate.SetResult();
                    Assert.That(await valueTask, Is.EqualTo(8));
                    Assert.That(await proxy.WaitValueAsync(3), Is.EqualTo(8));
                    Assert.That(state.Calls, Is.EqualTo(5));
                }
            }
        }

        /// <summary>
        /// Applies synchronous result transformation independently of caching
        /// </summary>
        private sealed class Multiplier : MethodAspect
        {
            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) * 2);
            }
        }

        /// <summary>
        /// Applies a genuinely awaited result transformation independently of caching
        /// </summary>
        private sealed class AwaitedMultiplier : AsyncMethodAspect
        {
            /// <inheritdoc/>
            public override async ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
                invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) * 2);
            }
        }

        /// <summary>
        /// Counts target execution and controls independent target suspension paths
        /// </summary>
        private sealed class TargetState
        {
            public int Calls;
            public readonly TaskCompletionSource TaskGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            public readonly TaskCompletionSource ValueGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        /// <summary>
        /// Supplies identical logical target results across supported return shapes
        /// </summary>
        private sealed class Target : ICacheCompositionContract
        {
            private readonly TargetState State;

            /// <summary>
            /// Initializes target observations and suspension gates
            /// </summary>
            /// <param name="state">Target observations</param>
            public Target(TargetState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public int Read(int value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return value + 1;
            }

            /// <inheritdoc/>
            public Task<int> ReadAsync(int value) => Task.FromResult(this.Read(value));

            /// <inheritdoc/>
            public ValueTask<int> ReadValueAsync(int value) => new ValueTask<int>(this.Read(value));

            /// <inheritdoc/>
            public async Task<int> WaitAsync(int value)
            {
                // This workload deliberately exercises synchronous calls alongside asynchronous calls
                // ReSharper disable once MethodHasAsyncOverload
                var result = this.Read(value);
                await this.State.TaskGate.Task.ConfigureAwait(false);
                return result;
            }

            /// <inheritdoc/>
            public async ValueTask<int> WaitValueAsync(int value)
            {
                // This workload deliberately exercises synchronous calls alongside asynchronous calls
                // ReSharper disable once MethodHasAsyncOverload
                var result = this.Read(value);
                await this.State.ValueGate.Task.ConfigureAwait(false);
                return result;
            }
        }
    }
}
