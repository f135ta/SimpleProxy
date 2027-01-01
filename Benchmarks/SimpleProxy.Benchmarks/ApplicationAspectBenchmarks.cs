namespace SimpleProxy.Benchmarks
{
    using BenchmarkDotNet.Attributes;
    using Caching;
    using Diagnostics;
    using Extensions;
    using Logging;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;
    using Workloads;

    /// <summary>
    /// Measures production aspect costs beyond an empty observational hook
    /// </summary>
    [MemoryDiagnoser]
    public class ApplicationAspectBenchmarks
    {
#pragma warning disable CA1859 // Match interface dispatch in direct and proxied benchmark calls
        private readonly IApplicationService Direct = new ApplicationService();
#pragma warning restore CA1859
        private ServiceProvider Services;
        private IApplicationService Proxy;

        /// <summary>
        /// Initializes disabled logging and diagnostics plus a warmed bounded cache
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            services.EnableSimpleProxy(configuration => configuration
                .AddInterceptor<LogAttribute, LogInterceptor>()
                .AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>()
                .AddInterceptor<CacheAttribute, CacheInterceptor>());

            services.AddSingletonWithProxy<IApplicationService, ApplicationService>();

            this.Services = services.BuildServiceProvider();
            this.Proxy = this.Services.GetRequiredService<IApplicationService>();
            this.Proxy.Cached();
        }

        /// <summary>
        /// Releases the provider after its isolated benchmark process finishes
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures the same target without application aspects
        /// </summary>
        /// <returns>Supplied value</returns>
        [Benchmark(Baseline = true)]
        public int DirectRead() => this.Direct.Read(42);

        /// <summary>
        /// Measures both logging and diagnostics when their log levels are disabled
        /// </summary>
        /// <returns>Supplied value after both lifecycles</returns>
        [Benchmark]
        public int DisabledLoggingAndDiagnostics() => this.Proxy.Read(42);

        /// <summary>
        /// Measures a warmed no-argument hit through the production cache aspect
        /// </summary>
        /// <returns>Cached target value</returns>
        [Benchmark]
        public int WarmCacheHit() => this.Proxy.Cached();
    }
}
