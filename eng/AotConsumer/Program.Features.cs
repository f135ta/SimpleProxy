namespace SimpleProxy.AotConsumer
{
    using System;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Caching;
    using Diagnostics;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Verifies new state, tracing and shared-miss behavior in the actual deployed executable
    /// </summary>
    internal static partial class Program
    {
        /// <summary>
        /// Exercises traced shared misses and invalidation while retaining caller activity ownership
        /// </summary>
        /// <param name="services">Active native consumer scope</param>
        /// <returns>Completion after the deployed feature checks</returns>
        private static async Task VerifyFeaturesAsync(IServiceProvider services)
        {
            var state = services.GetRequiredService<FeatureState>();
            using (var listener = new ActivityListener())
            using (var parent = new Activity("native-parent").Start())
            {
                listener.ShouldListenTo = static source => source.Name == TracingInterceptor.ActivitySourceName;
                listener.Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded;
                listener.ActivityStopped = _ => { Interlocked.Increment(ref state.StoppedActivities); };
                ActivitySource.AddActivityListener(listener);
                var proxy = services.GetRequiredService<IFeatureContract>();
                var first = proxy.FetchAsync(1, CancellationToken.None);
                var follower = proxy.FetchAsync(1, CancellationToken.None);
                Require(ReferenceEquals(Activity.Current, parent), "Tracing leaked activity into the caller");
                Require(state.Calls == 1, "Native cache misses did not share target work");
                state.Gate.SetResult(7);
                Require(await first == 7 && await follower == 7, "Native shared result failed");
                Require(state.SawTargetActivity && ReferenceEquals(Activity.Current, parent), "Native tracing lost target correlation or caller restoration");
                Require(await proxy.FetchAsync(1, CancellationToken.None) == 7 && state.Calls == 1, "Native shared result was not cached");
                CacheInterceptor.Invalidate(proxy, typeof(IFeatureContract).GetMethod(nameof(IFeatureContract.FetchAsync))!);
                state.Gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                var fresh = proxy.FetchAsync(1, CancellationToken.None);
                state.Gate.SetResult(8);
                Require(await fresh == 8 && state.Calls == 2, "Native operation invalidation failed");
                CacheInterceptor.Invalidate(proxy);
                state.Gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                var invalidated = proxy.FetchAsync(1, CancellationToken.None);
                state.Gate.SetResult(9);
                Require(await invalidated == 9 && state.Calls == 3, "Native proxy invalidation failed");
                CacheInterceptor.Invalidate(proxy);
                state.Gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                var failedProducer = proxy.FetchAsync(1, CancellationToken.None);
                var failedWaiter = proxy.FetchAsync(1, CancellationToken.None);
                var expected = new ApplicationException("Expected shared native failure");
                state.Gate.SetException(expected);
                foreach (var failed in new[] { failedProducer, failedWaiter })
                {
                    try
                    {
                        await failed;
                        throw new InvalidOperationException("Native shared failure was hidden");
                    }
                    catch (ApplicationException failure)
                    {
                        Require(ReferenceEquals(expected, failure), "Native shared failure identity changed");
                    }
                }

                state.Gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                var retry = proxy.FetchAsync(1, CancellationToken.None);
                state.Gate.SetResult(10);
                Require(await retry == 10 && state.Calls == 5, "Native failed producer was not released for retry");
                Require(state.StoppedActivities >= 8, "Native activity cleanup did not complete");
            }

            Console.WriteLine("Feature deployment checks passed: typed state, traced shared misses, failure retry, invalidation and ambient activity restoration");
        }

        /// <summary>
        /// Combines traced target work with optional coalescing in a statically rooted native contract
        /// </summary>
        public interface IFeatureContract
        {
            /// <summary>
            /// Shares a pending target result by immutable key
            /// </summary>
            /// <param name="key">Immutable key</param>
            /// <param name="cancellationToken">Caller cancellation</param>
            /// <returns>Controlled native result</returns>
            [Trace]
            [Cache(CoalesceMisses = true)]
            Task<int> FetchAsync(int key, CancellationToken cancellationToken);
        }

        /// <summary>
        /// Observes traced execution across an actual incomplete await
        /// </summary>
        private sealed class FeatureTarget : IFeatureContract
        {
            private readonly FeatureState Observations;

            /// <summary>
            /// Captures native feature observations
            /// </summary>
            /// <param name="state">Native check state</param>
            public FeatureTarget(FeatureState state)
            {
                this.Observations = state;
            }

            /// <inheritdoc/>
            public async Task<int> FetchAsync(int key, CancellationToken cancellationToken)
            {
                this.Observations.Calls++;
                var activity = Activity.Current;
                var result = await this.Observations.Gate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                this.Observations.SawTargetActivity = activity != null && ReferenceEquals(activity, Activity.Current);
                return result;
            }
        }

        /// <summary>
        /// Retains bounded native test gates and observations
        /// </summary>
        private sealed class FeatureState
        {
            internal TaskCompletionSource<int> Gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal int Calls;
            internal int StoppedActivities;
            internal bool SawTargetActivity;
        }
    }
}
