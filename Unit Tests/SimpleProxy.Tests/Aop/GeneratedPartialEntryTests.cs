#pragma warning disable CA1861 // Keep expected arrays local to independent test cases
namespace SimpleProxy.Tests.Aop
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies partial entry unwinds only entered aspects in reverse order
    /// </summary>
    public sealed class GeneratedPartialEntryTests
    {
        /// <summary>
        /// Verifies the failing entry receives failure and cleanup hooks while later aspects remain untouched
        /// </summary>
        /// <param name="asynchronous">Whether entry suspends before raising the failure</param>
        /// <returns>Completion after partial-entry assertions</returns>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_SecondEntryFailure_When_MultipleAspectsSelected_Should_UnwindOnlyEnteredAspects(bool asynchronous)
        {
            var events = new List<string>();
            var services = new ServiceCollection();
            services.AddSingleton(events);
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = services.BuildServiceProvider())
            {
                var target = new GeneratedAopService();
                var configuration = new SimpleProxyConfiguration()
                    .AddGlobalAspect<FirstAspect>(order: 0)
                    .AddGlobalAspect<FailingAspect>(order: 10)
                    .AddGlobalAspect<LastAspect>(order: 20);
                var proxy = new LifecycleProxyAspect<GeneratedAopService>(target, provider, configuration);
                // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
                // ReSharper disable once UseAwaitUsing
                using (proxy)
                {
                    if (asynchronous)
                    {
                        await Assert.ThrowsAsync<ApplicationException>(async () => await ((IGeneratedAopService)proxy).CompletedAsync(1));
                    }
                    else
                    {
                        Assert.Throws<ApplicationException>(() => ((IGeneratedAopService)proxy).Echo(1));
                    }

                    Assert.That(target.Calls, Is.Zero);
                    Assert.That(events, Is.EqualTo(new[] { "first.before", "second.before", "second.exception", "first.exception", "second.finally", "first.finally" }));
                }
            }
        }

        /// <summary>
        /// Records lifecycle order through synchronous and genuinely suspended entry hooks
        /// </summary>
        private abstract class TraceAspect : AsyncMethodAspect
        {
            private readonly List<string> Events;
            private readonly string Name;
            private readonly bool Fails;

            /// <summary>
            /// Initializes a reusable trace aspect without invocation-local fields
            /// </summary>
            /// <param name="events">Per-test trace observations</param>
            /// <param name="name">Aspect trace label</param>
            /// <param name="fails">Whether entry raises the controlled failure</param>
            protected TraceAspect(List<string> events, string name, bool fails = false)
            {
                this.Events = events;
                this.Name = name;
                this.Fails = fails;
            }

            /// <inheritdoc/>
            public override bool RequiresAsynchronousOperation => false;

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.Enter();
            }

            /// <inheritdoc/>
            public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
                this.Enter();
            }

            /// <inheritdoc/>
            public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.Events.Add(this.Name + ".exception");
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.Events.Add(this.Name + ".finally");
            }

            /// <summary>
            /// Records entry and raises the controlled failure when selected
            /// </summary>
            private void Enter()
            {
                this.Events.Add(this.Name + ".before");

                if (this.Fails)
                {
                    throw new ApplicationException("Controlled entry failure");
                }
            }
        }

        /// <summary>
        /// Enters before the failing aspect
        /// </summary>
        private sealed class FirstAspect : TraceAspect
        {
            /// <summary>
            /// Initializes the first aspect trace
            /// </summary>
            /// <param name="events">Per-test trace observations</param>
            public FirstAspect(List<string> events) : base(events, "first")
            {
            }
        }

        /// <summary>
        /// Raises the controlled partial-entry failure
        /// </summary>
        private sealed class FailingAspect : TraceAspect
        {
            /// <summary>
            /// Initializes the failing aspect trace
            /// </summary>
            /// <param name="events">Per-test trace observations</param>
            public FailingAspect(List<string> events) : base(events, "second", true)
            {
            }
        }

        /// <summary>
        /// Must remain untouched after the preceding entry fails
        /// </summary>
        private sealed class LastAspect : TraceAspect
        {
            /// <summary>
            /// Initializes the unentered aspect trace
            /// </summary>
            /// <param name="events">Per-test trace observations</param>
            public LastAspect(List<string> events) : base(events, "last")
            {
            }
        }
    }
}
#pragma warning restore CA1861
