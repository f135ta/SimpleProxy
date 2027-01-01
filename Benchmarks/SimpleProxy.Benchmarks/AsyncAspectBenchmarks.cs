namespace SimpleProxy.Benchmarks
{
    using BenchmarkDotNet.Attributes;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Threading.Tasks;
    using Workloads;

    /// <summary>
    /// Measures all asynchronous result shapes with completed and suspended aspect lifecycles
    /// </summary>
    [MemoryDiagnoser]
    public class AsyncAspectBenchmarks
    {
        private ServiceProvider Services;
        private IAlternativeService Proxy;

        /// <summary>
        /// Gets or sets the lifecycle behavior selected for an isolated benchmark process
        /// </summary>
        [Params(HookMode.Synchronous, HookMode.Completed, HookMode.Suspended)]
        // BenchmarkDotNet writes this parameter through reflection
        // ReSharper disable once UnusedAutoPropertyAccessor.Global
        public HookMode Mode { get; set; }

        /// <summary>
        /// Resolves one generated proxy with the selected hook completion behavior
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.EnableSimpleProxy(configuration =>
            {
                switch (this.Mode)
                {
                    case HookMode.Synchronous:
                        configuration.AddInterceptor<MeasureAttribute, MeasureInterceptor>();
                        break;
                    case HookMode.Completed:
                        configuration.AddInterceptor<MeasureAttribute, CompletedAspect>();
                        break;
                    case HookMode.Suspended:
                        configuration.AddInterceptor<MeasureAttribute, SuspendedAspect>();
                        break;
                    default:
                        throw new InvalidOperationException("Unknown benchmark hook mode");
                }
            });

            services.AddSingletonWithProxy<IAlternativeService, AlternativeService>();

            this.Services = services.BuildServiceProvider();
            this.Proxy = this.Services.GetRequiredService<IAlternativeService>();
        }

        /// <summary>
        /// Releases the benchmark provider after its isolated workload finishes
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures an already completed task through the selected lifecycle
        /// </summary>
        /// <returns>Target result after every hook finishes</returns>
        [Benchmark]
        public Task<int> CompletedTask() => this.Proxy.CompletedAsync(41);

        /// <summary>
        /// Measures an inline value task through the selected lifecycle
        /// </summary>
        /// <returns>Target result after every hook finishes</returns>
        [Benchmark]
        public ValueTask<int> CompletedValueTask() => this.Proxy.CompletedValueAsync(41);

        /// <summary>
        /// Measures a yielding task through the selected lifecycle
        /// </summary>
        /// <returns>Target result after suspension and every hook</returns>
        [Benchmark]
        public Task<int> YieldingTask() => this.Proxy.YieldingAsync(41);

        /// <summary>
        /// Measures a yielding value task through the selected lifecycle
        /// </summary>
        /// <returns>Target result after suspension and every hook</returns>
        [Benchmark]
        public ValueTask<int> YieldingValueTask() => this.Proxy.YieldingValueAsync(41);

        /// <summary>
        /// Uses awaited hook contracts that complete without scheduling continuations
        /// </summary>
        private sealed class CompletedAspect : AsyncMethodAspect
        {
            /// <inheritdoc/>
            public override bool RequiresAsynchronousOperation => false;
        }

        /// <summary>
        /// Schedules entry, successful completion and cleanup continuations for each call
        /// </summary>
        private sealed class SuspendedAspect : AsyncMethodAspect
        {
            /// <inheritdoc/>
            public override bool RequiresAsynchronousOperation => false;

            /// <inheritdoc/>
            public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
            }

            /// <inheritdoc/>
            public override async ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
            }

            /// <inheritdoc/>
            public override async ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
            }
        }
    }
}
