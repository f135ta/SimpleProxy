namespace SimpleProxy.Benchmarks
{
    using BenchmarkDotNet.Attributes;
    using Extensions;
    using Interfaces;
    using Microsoft.Extensions.DependencyInjection;
    using System.Threading.Tasks;

    /// <summary>
    /// Measures steady-state invocation and warmed proxy creation with identical workloads
    /// </summary>
    [MemoryDiagnoser]
    public class ProxyBenchmarks
    {
#pragma warning disable CA1859 // Match interface dispatch in direct and proxied benchmark calls
        private readonly IBenchmarkService Direct = new BenchmarkService();
#pragma warning restore CA1859
        private ServiceProvider Services;
        private IBenchmarkService Proxy;

        /// <summary>
        /// Builds one container and warms the generated proxy type before measurement
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.EnableSimpleProxy(options => options.AddInterceptor<MeasureAttribute, MeasureInterceptor>());
            services.AddTransientWithProxy<IBenchmarkService, BenchmarkService>();
            this.Services = services.BuildServiceProvider();
            this.Proxy = this.Services.GetRequiredService<IBenchmarkService>();
        }

        /// <summary>
        /// Disposes the benchmark container after its workload completes
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures an interface call without a proxy
        /// </summary>
        /// <returns>Incremented value</returns>
        [Benchmark(Baseline = true)]
        public int DirectSync() => this.Direct.Plain(41);

        /// <summary>
        /// Measures a proxied method without configured attributes
        /// </summary>
        /// <returns>Incremented value</returns>
        [Benchmark]
        public int PlainProxy() => this.Proxy.Plain(41);

        /// <summary>
        /// Measures synchronous interception through the complete service pipeline
        /// </summary>
        /// <returns>Incremented value</returns>
        [Benchmark]
        public int InterceptedSync() => this.Proxy.Decorated(41);

        /// <summary>
        /// Measures an already completed task without a proxy
        /// </summary>
        /// <returns>Task containing the incremented value</returns>
        [Benchmark]
        public Task<int> DirectCompletedTask() => this.Direct.CompletedAsync(41);

        /// <summary>
        /// Measures interception of an already completed task
        /// </summary>
        /// <returns>Task containing the incremented value</returns>
        [Benchmark]
        public Task<int> InterceptedCompletedTask() => this.Proxy.CompletedAsync(41);

        /// <summary>
        /// Measures a yielding task without a proxy
        /// </summary>
        /// <returns>Task containing the incremented value</returns>
        [Benchmark]
        public Task<int> DirectYieldingTask() => this.Direct.YieldingAsync(41);

        /// <summary>
        /// Measures interception of an operation that suspends asynchronously
        /// </summary>
        /// <returns>Task containing the incremented value</returns>
        [Benchmark]
        public Task<int> InterceptedYieldingTask() => this.Proxy.YieldingAsync(41);

        /// <summary>
        /// Measures target and proxy creation after the generated type has been cached
        /// </summary>
        /// <returns>New transient proxy</returns>
        [Benchmark]
        public IBenchmarkService CreateWarmProxy() => this.Services.GetRequiredService<IBenchmarkService>();
    }
}
