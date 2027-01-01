#nullable enable
namespace SimpleProxy.Benchmarks
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using BenchmarkDotNet.Attributes;
    using Caching;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Measures normal/shared hits and gated eight-caller misses with identical target completion
    /// </summary>
    [MemoryDiagnoser]
    public class CacheSharingBenchmarks
    {
        private ServiceProvider Services = null!;
        private ICached Proxy = null!;
        private readonly State Observations = new State();
        private int NextKey;

        /// <summary>
        /// Warms both cache policies outside the measured hot-hit paths
        /// </summary>
        /// <returns>Completion after both caches are warm</returns>
        [GlobalSetup]
        public async Task SetupAsync()
        {
            var services = new ServiceCollection();
            services.AddSingleton(this.Observations);
            services.EnableSimpleProxy(options => options.AddInterceptor<CacheAttribute, CacheInterceptor>());
            services.AddSingletonWithProxy<ICached, Target>();
            this.Services = services.BuildServiceProvider();
            this.Proxy = this.Services.GetRequiredService<ICached>();
            await this.Proxy.OrdinaryHitAsync();
            await this.Proxy.SharedHitAsync();
        }

        /// <summary>
        /// Releases the isolated provider
        /// </summary>
        [GlobalCleanup]
        public void Cleanup() => this.Services.Dispose();

        /// <summary>
        /// Measures a normal completed-task cache hit
        /// </summary>
        /// <returns>Cached logical result</returns>
        [Benchmark]
        public Task<int> OrdinaryHit() => this.Proxy.OrdinaryHitAsync();

        /// <summary>
        /// Measures the optional awaited sharing policy on a completed-task cache hit
        /// </summary>
        /// <returns>Cached logical result</returns>
        [Benchmark]
        public Task<int> SharedHit() => this.Proxy.SharedHitAsync();

        /// <summary>
        /// Starts eight independent target executions before releasing their common completion gate
        /// </summary>
        /// <returns>Completion after all callers observe their result</returns>
        [Benchmark(OperationsPerInvoke = 8)]
        public Task OrdinaryMissBurst() => this.RunBurstAsync(false);

        /// <summary>
        /// Shares exactly one target execution among eight pending callers
        /// </summary>
        /// <returns>Completion after all callers observe their result</returns>
        [Benchmark(OperationsPerInvoke = 8)]
        public Task SharedMissBurst() => this.RunBurstAsync(true);

        /// <summary>
        /// Executes equivalent gated work and checks producer counts before target completion
        /// </summary>
        /// <param name="shared">Whether callers share their target execution</param>
        /// <returns>Completion after the complete burst</returns>
        private async Task RunBurstAsync(bool shared)
        {
            var key = ++this.NextKey;
            var before = this.Observations.Calls;
            var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.Observations.Gate = gate;
            var calls = new Task<int>[8];
            for (var index = 0; index < calls.Length; index++)
            {
                calls[index] = shared ? this.Proxy.SharedMissAsync(key) : this.Proxy.OrdinaryMissAsync(key);
            }

            if (this.Observations.Calls - before != (shared ? 1 : 8))
            {
                throw new InvalidOperationException("The benchmark did not exercise the expected producer count");
            }

            gate.SetResult(key);
            await Task.WhenAll(calls).ConfigureAwait(false);
        }

        /// <summary>
        /// Defines ordinary and opt-in asynchronous cache policies
        /// </summary>
        public interface ICached
        {
            /// <summary>
            /// Returns a normal warmed cache hit
            /// </summary>
            /// <returns>Cached value</returns>
            [Cache]
            Task<int> OrdinaryHitAsync();

            /// <summary>
            /// Returns a warmed hit with miss sharing enabled
            /// </summary>
            /// <returns>Cached value</returns>
            [Cache(CoalesceMisses = true)]
            Task<int> SharedHitAsync();

            /// <summary>
            /// Executes independent misses for one immutable key
            /// </summary>
            /// <param name="key">Unique burst key</param>
            /// <returns>Gated target result</returns>
            [Cache]
            Task<int> OrdinaryMissAsync(int key);

            /// <summary>
            /// Shares pending misses for one immutable key
            /// </summary>
            /// <param name="key">Unique burst key</param>
            /// <returns>Gated target result</returns>
            [Cache(CoalesceMisses = true)]
            Task<int> SharedMissAsync(int key);
        }

        /// <summary>
        /// Retains the current burst's target gate and execution count
        /// </summary>
        private sealed class State
        {
            internal TaskCompletionSource<int> Gate = null!;
            internal int Calls;
        }

        /// <summary>
        /// Supplies identical task completion while recording actual target execution
        /// </summary>
        private sealed class Target : ICached
        {
            private readonly State State;

            /// <summary>
            /// Captures the target work gate
            /// </summary>
            /// <param name="state">Burst observations</param>
            public Target(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public Task<int> OrdinaryHitAsync() => Task.FromResult(42);

            /// <inheritdoc/>
            public Task<int> SharedHitAsync() => Task.FromResult(42);

            /// <inheritdoc/>
            public Task<int> OrdinaryMissAsync(int key)
            {
                Interlocked.Increment(ref this.State.Calls);
                return this.State.Gate.Task;
            }

            /// <inheritdoc/>
            public Task<int> SharedMissAsync(int key)
            {
                Interlocked.Increment(ref this.State.Calls);
                return this.State.Gate.Task;
            }
        }
    }
}
