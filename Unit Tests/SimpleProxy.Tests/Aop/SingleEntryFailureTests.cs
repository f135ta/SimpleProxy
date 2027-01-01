#pragma warning disable CA1861 // Keep expected arrays local to independent test cases
namespace SimpleProxy.Tests.Aop
{
    using System;
    using System.Collections.Generic;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies a single entered aspect unwinds correctly within a multi-aspect plan
    /// </summary>
    public sealed class SingleEntryFailureTests
    {
        /// <summary>
        /// Verifies failed first entry preserves failure identity and aggregates a cleanup failure in order
        /// </summary>
        /// <param name="cleanupFails">Whether the entered aspect also fails during cleanup</param>
        [TestCase(false)]
        [TestCase(true)]
        public void Given_FirstEntryFailure_When_MultipleAspectsSelected_Should_CleanOnlyEnteredAspect(bool cleanupFails)
        {
            var state = new State(cleanupFails);
            var configuration = new SimpleProxyConfiguration().AddGlobalAspect<EntryAspect>().AddGlobalAspect<UnenteredAspect>();
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var target = new GeneratedAopService();
                var proxy = Proxy.Create<IGeneratedAopService>(target, services, configuration);
                using ((IDisposable)proxy)
                {
                    if (cleanupFails)
                    {
                        var failure = Assert.Throws<AggregateException>(() => proxy.Echo(1)) ?? throw new AssertionException("Entry and cleanup must both fail");
                        Assert.That(failure.InnerExceptions, Is.EqualTo(new Exception[] { state.Primary, state.Cleanup }));
                    }
                    else
                    {
                        Assert.That(Assert.Throws<ApplicationException>(() => proxy.Echo(1)), Is.SameAs(state.Primary));
                    }

                    Assert.That(target.Calls, Is.Zero);
                    Assert.That(state.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
                }
            }
        }

        /// <summary>
        /// Owns deterministic failure identities and lifecycle observations
        /// </summary>
        private sealed class State
        {
            internal readonly List<string> Events = new List<string>();
            internal readonly ApplicationException Primary = new ApplicationException("Entry failure");
            internal readonly InvalidOperationException Cleanup = new InvalidOperationException("Cleanup failure");
            internal readonly bool CleanupFails;

            /// <summary>
            /// Selects whether cleanup raises a secondary failure
            /// </summary>
            /// <param name="cleanupFails">Whether cleanup fails</param>
            public State(bool cleanupFails)
            {
                this.CleanupFails = cleanupFails;
            }
        }

        /// <summary>
        /// Fails during entry and records every applicable unwind hook
        /// </summary>
        private sealed class EntryAspect : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Initializes independent failure observations
            /// </summary>
            /// <param name="state">Per-test observations and failure identities</param>
            public EntryAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Add("before");
                throw this.State.Primary;
            }

            /// <inheritdoc/>
            public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Add("exception");
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Add("finally");

                if (this.State.CleanupFails)
                {
                    throw this.State.Cleanup;
                }
            }
        }

        /// <summary>
        /// Rejects hooks for an aspect that the failed lifecycle never entered
        /// </summary>
        private sealed class UnenteredAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                throw new InvalidOperationException("Unentered aspect received an entry hook");
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                throw new InvalidOperationException("Unentered aspect received a cleanup hook");
            }
        }
    }
}
#pragma warning restore CA1861
