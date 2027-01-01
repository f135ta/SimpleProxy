namespace SimpleProxy.Tests.Aop
{
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Checks malformed targets expose consistent failures through both aspect pipelines
    /// </summary>
    public sealed class GeneratedInvalidTaskTests
    {
        /// <summary>
        /// Verifies null target tasks run exception and cleanup hooks with an actionable failure
        /// </summary>
        /// <param name="awaitedAspect">Whether the selected aspect supports awaited hooks</param>
        /// <param name="hasResult">Whether the target task has a logical result</param>
        /// <returns>Completion after failure and cleanup assertions</returns>
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task Given_NullTargetTask_When_Intercepted_Should_ReportInvalidTargetAndCleanUp(bool awaitedAspect, bool hasResult)
        {
            var state = new State();
            var services = new ServiceCollection();
            services.AddSingleton(state);
            services.EnableSimpleProxy(configuration =>
            {
                if (awaitedAspect)
                {
                    configuration.AddGlobalAspect<AwaitedAspect>();
                }
                else
                {
                    configuration.AddGlobalAspect<SynchronousAspect>();
                }
            });
            services.AddScopedWithProxy<IInvalidTaskContract, InvalidTarget>();
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<IInvalidTaskContract>();
                    var failure = await Assert.ThrowsAsync<InvalidOperationException>(async () => await (hasResult ? proxy.ReadAsync() : proxy.RunAsync())) ?? throw new AssertionException("The target must fail with a null-task error");
                    Assert.That(failure.Message, Does.Contain("null task"));
                    Assert.That(state.Failure, Is.SameAs(failure));
                    Assert.That(state.Cleanups, Is.EqualTo(1));
                }
            }
        }

        /// <summary>
        /// Captures failure identity and cleanup count for one proxy invocation
        /// </summary>
        private sealed class State
        {
            internal Exception Failure;
            internal int Cleanups;
        }

        /// <summary>
        /// Provides deliberately malformed task results
        /// </summary>
        private sealed class InvalidTarget : IInvalidTaskContract
        {
            /// <inheritdoc/>
            public Task RunAsync() => null;

            /// <inheritdoc/>
            public Task<int> ReadAsync() => null;
        }

        /// <summary>
        /// Observes malformed results through synchronous lifecycle hooks
        /// </summary>
        private sealed class SynchronousAspect : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Captures the per-test lifecycle observer
            /// </summary>
            /// <param name="state">Failure and cleanup observations</param>
            public SynchronousAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Failure = invocation.Exception;
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Cleanups++;
            }
        }

        /// <summary>
        /// Observes malformed results through awaited lifecycle hooks
        /// </summary>
        private sealed class AwaitedAspect : AsyncMethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Captures the per-test lifecycle observer
            /// </summary>
            /// <param name="state">Failure and cleanup observations</param>
            public AwaitedAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override ValueTask OnExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Failure = invocation.Exception;
                return ValueTask.CompletedTask;
            }

            /// <inheritdoc/>
            public override ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Cleanups++;
                return ValueTask.CompletedTask;
            }
        }
    }
}
