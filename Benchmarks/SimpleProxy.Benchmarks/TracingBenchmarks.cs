#nullable enable
namespace SimpleProxy.Benchmarks
{
    using System.Diagnostics;
    using System.Threading.Tasks;
    using BenchmarkDotNet.Attributes;
    using Diagnostics;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Measures optional tracing with no listener, declined sampling and recorded activities without an exporter
    /// </summary>
    [MemoryDiagnoser]
    public class TracingBenchmarks
    {
        private ServiceProvider Services = null!;
        private ITraced Proxy = null!;
        private ActivityListener? Listener;

        /// <summary>
        /// Gets or sets the listener policy used by this isolated benchmark process
        /// </summary>
        [Params("NoListener", "SampledOut", "Recorded")]
        public string Mode { get; set; } = "NoListener";

        /// <summary>
        /// Builds the traced proxy and optional listener before measurement
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            if (this.Mode != "NoListener")
            {
                this.Listener = new ActivityListener
                {
                    ShouldListenTo = static source => source.Name == TracingInterceptor.ActivitySourceName,
                    Sample = (ref _) => this.Mode == "Recorded" ? ActivitySamplingResult.AllDataAndRecorded : ActivitySamplingResult.None
                };
                ActivitySource.AddActivityListener(this.Listener);
            }

            var services = new ServiceCollection();
            services.EnableSimpleProxy(options => options.AddInterceptor<TraceAttribute, TracingInterceptor>());
            services.AddSingletonWithProxy<ITraced, Target>();
            this.Services = services.BuildServiceProvider();
            this.Proxy = this.Services.GetRequiredService<ITraced>();
            this.Proxy.Read(42);
        }

        /// <summary>
        /// Releases the listener and dependency provider owned by this benchmark
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            this.Listener?.Dispose();
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures a traced synchronous call under the selected sampling policy
        /// </summary>
        /// <returns>Target result</returns>
        [Benchmark]
        public int Synchronous() => this.Proxy.Read(42);

        /// <summary>
        /// Measures tracing around a completed task, including the target's task allocation
        /// </summary>
        /// <returns>Target result</returns>
        [Benchmark]
        public Task<int> CompletedTask() => this.Proxy.ReadAsync(42);

        /// <summary>
        /// Defines traced operation shapes used by the benchmark
        /// </summary>
        public interface ITraced
        {
            /// <summary>
            /// Returns an integer synchronously
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged input</returns>
            [Trace]
            int Read(int value);

            /// <summary>
            /// Returns an integer in a completed task
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Completed input value</returns>
            [Trace]
            Task<int> ReadAsync(int value);
        }

        /// <summary>
        /// Supplies identical target work for each sampling policy
        /// </summary>
        private sealed class Target : ITraced
        {
            /// <inheritdoc/>
            public int Read(int value) => value;

            /// <inheritdoc/>
            public Task<int> ReadAsync(int value) => Task.FromResult(value);
        }
    }
}
