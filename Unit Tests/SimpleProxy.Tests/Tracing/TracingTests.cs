#nullable enable
namespace SimpleProxy.Tests.Tracing
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading.Tasks;
    using Diagnostics;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies opt-in activity parenting, failure status, asynchronous cleanup and listener-free allocation
    /// </summary>
    [NonParallelizable]
    public sealed class TracingTests
    {
        /// <summary>
        /// Avoids activity and state allocation when no listener subscribes to the source
        /// </summary>
        [Test]
        public void Given_NoListener_When_TracedCallsWarm_Should_AllocateNothing()
        {
            using (var provider = CreateProvider())
            {
                var proxy = provider.GetRequiredService<IContract>();
                for (var index = 0; index < 10000; index++)
                {
                    proxy.Read(index);
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var index = 0; index < 10000; index++)
                {
                    proxy.Read(index);
                }

                Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            }
        }

        /// <summary>
        /// Honors a listener's sampling decision without starting activities or changing target ambient scope
        /// </summary>
        [Test]
        public void Given_SamplingDeclined_When_Invoked_Should_CreateNoActivity()
        {
            var started = 0;
            var sampled = 0;
            using (var listener = new ActivityListener())
            using (var provider = CreateProvider())
            {
                listener.ShouldListenTo = static source => source.Name == TracingInterceptor.ActivitySourceName;
                listener.Sample = (ref _) => { sampled++; return ActivitySamplingResult.None; };
                listener.ActivityStarted = _ => { started++; };
                ActivitySource.AddActivityListener(listener);
                var parent = Activity.Current;
                Assert.That(provider.GetRequiredService<IContract>().Read(3), Is.EqualTo(3));
                Assert.That(sampled, Is.GreaterThan(0));
                Assert.That(started, Is.Zero);
                Assert.That(Activity.Current, Is.SameAs(parent));
            }
        }
        /// <summary>
        /// Retains parent correlation and closes spans after awaited completion without recording payloads
        /// </summary>
        /// <param name="shape">Task or ValueTask result shape to exercise</param>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public async Task Given_Listener_When_OperationSuspends_Should_PreserveParentAndCloseActivity(int shape)
        {
            var stopped = new List<Activity>();
            using (var listener = new ActivityListener())
            using (var provider = CreateProvider())
            using (var parent = new Activity("parent").Start())
            {
                listener.ShouldListenTo = static source => source.Name == TracingInterceptor.ActivitySourceName;
                listener.Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded;
                listener.ActivityStopped = activity => { stopped.Add(activity); };
                ActivitySource.AddActivityListener(listener);
                var proxy = provider.GetRequiredService<IContract>();
                switch (shape)
                {
                    case 0:
                        Assert.That(await proxy.ReadAsync(4), Is.EqualTo(4));
                        break;
                    case 1:
                        Assert.That(await proxy.ReadValueAsync(4), Is.EqualTo(4));
                        break;
                    case 2:
                        await proxy.RunAsync();
                        break;
                    default:
                        await proxy.RunValueAsync();
                        break;
                }
                Assert.That(Activity.Current, Is.SameAs(parent));
                Assert.That(stopped, Has.Count.EqualTo(1));
                Assert.That(stopped[0].ParentSpanId, Is.EqualTo(parent.SpanId));
                var state = provider.GetRequiredService<State>();
                Assert.That(state.Before, Is.SameAs(stopped[0]));
                Assert.That(state.After, Is.SameAs(stopped[0]));
                Assert.That(stopped[0].GetTagItem("code.function.name"), Is.Not.Null);
                Assert.That(stopped[0].Status, Is.EqualTo(ActivityStatusCode.Unset));
                Assert.That(stopped[0].GetTagItem("arguments"), Is.Null);
            }
        }

        /// <summary>
        /// Reports failure type without exception messages or argument values and restores the previous activity
        /// </summary>
        [Test]
        public void Given_TargetFailure_When_Tracing_Should_MarkErrorAndRestoreActivity()
        {
            var stopped = new List<Activity>();
            using (var listener = new ActivityListener())
            using (var provider = CreateProvider())
            {
                var parent = Activity.Current;
                listener.ShouldListenTo = static source => source.Name == TracingInterceptor.ActivitySourceName;
                listener.Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded;
                listener.ActivityStopped = activity => { stopped.Add(activity); };
                ActivitySource.AddActivityListener(listener);
                var proxy = provider.GetRequiredService<IContract>();
                Assert.Throws<ApplicationException>(() => proxy.Fail());
                Assert.That(Activity.Current, Is.SameAs(parent));
                Assert.That(stopped, Has.Count.EqualTo(1));
                Assert.That(stopped[0].Status, Is.EqualTo(ActivityStatusCode.Error));
                Assert.That(stopped[0].GetTagItem("error.type"), Is.EqualTo(typeof(ApplicationException).FullName));
                Assert.That(stopped[0].GetTagItem("exception.message"), Is.Null);
            }
        }

        /// <summary>
        /// Creates an isolated provider with annotation-selected tracing
        /// </summary>
        /// <returns>Caller-owned dependency provider</returns>
        private static ServiceProvider CreateProvider()
        {
            var services = new ServiceCollection();
            services.AddSingleton<State>();
            services.EnableSimpleProxy(options => options.AddInterceptor<TraceAttribute, TracingInterceptor>().AddGlobalAspect<TracingInterceptor>());
            services.AddTransientWithProxy<IContract, Target>();
            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Supplies traced synchronous, awaited and failing operations
        /// </summary>
        public interface IContract
        {
            /// <summary>
            /// Returns an input without activity payload capture
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged input</returns>
            [Trace]
            int Read(int value);

            /// <summary>
            /// Suspends while an activity is active
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged input</returns>
            [Trace]
            Task<int> ReadAsync(int value);

            /// <summary>
            /// Suspends using a ValueTask result
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged input</returns>
            [Trace]
            ValueTask<int> ReadValueAsync(int value);

            /// <summary>
            /// Suspends without a logical Task result
            /// </summary>
            /// <returns>Operation completion</returns>
            [Trace]
            Task RunAsync();

            /// <summary>
            /// Suspends without a logical ValueTask result
            /// </summary>
            /// <returns>Operation completion</returns>
            [Trace]
            ValueTask RunValueAsync();

            /// <summary>
            /// Raises a traceable failure
            /// </summary>
            [Trace]
            void Fail();
        }

        /// <summary>
        /// Supplies actual service calls through the generated wrapper
        /// </summary>
        private sealed class Target : IContract
        {
            private readonly State State;

            /// <summary>
            /// Captures ambient scope observations
            /// </summary>
            /// <param name="state">Test observations</param>
            public Target(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public int Read(int value) => value;

            /// <inheritdoc/>
            public async Task<int> ReadAsync(int value)
            {
                this.State.Before = Activity.Current;
                await Task.Yield();
                this.State.After = Activity.Current;
                return value;
            }

            /// <inheritdoc/>
            public void Fail() => throw new ApplicationException("Sensitive example failure");

            /// <inheritdoc/>
            public async ValueTask<int> ReadValueAsync(int value)
            {
                this.State.Before = Activity.Current;
                await Task.Yield();
                this.State.After = Activity.Current;
                return value;
            }

            /// <inheritdoc/>
            public async Task RunAsync()
            {
                this.State.Before = Activity.Current;
                await Task.Yield();
                this.State.After = Activity.Current;
            }

            /// <inheritdoc/>
            public async ValueTask RunValueAsync()
            {
                this.State.Before = Activity.Current;
                await Task.Yield();
                this.State.After = Activity.Current;
            }
        }
        /// <summary>
        /// Retains the target's ambient activity before and after suspension
        /// </summary>
        private sealed class State
        {
            internal Activity? Before;
            internal Activity? After;
        }
    }
}
