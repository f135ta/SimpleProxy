namespace SimpleProxy.Benchmarks
{
    using System;
    using System.Threading.Tasks;
    using BenchmarkDotNet.Attributes;
    using Configuration;
    using Workloads;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Compares complete generated aspect lifecycles with direct targets and registered generated proxies
    /// </summary>
    [MemoryDiagnoser]
    public class GeneratedAopBenchmarks
    {
#pragma warning disable CA1859 // Match interface dispatch in direct and proxied benchmark calls
        private IAlternativeService Direct;
#pragma warning restore CA1859
        private IAlternativeService Generated;
        private IAlternativeService Registered;
        private ServiceProvider Services;

        /// <summary>
        /// Initializes equal no-op aspect workloads against the same target implementation
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.EnableSimpleProxy(configuration => configuration.AddInterceptor<MeasureAttribute, MeasureInterceptor>());
            services.AddSingletonWithProxy<IAlternativeService, AlternativeService>();
            this.Services = services.BuildServiceProvider();
            this.Registered = this.Services.GetRequiredService<IAlternativeService>();
            var target = new AlternativeService();
            this.Direct = target;
            this.Generated = new GeneratedServiceProxyAspect<AlternativeService>(target, this.Services, new SimpleProxyConfiguration().AddAspect<MeasureAttribute, MeasureInterceptor>());
        }

        /// <summary>
        /// Disposes both comparison scopes after measurement
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            ((IDisposable)this.Generated).Dispose();
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures synchronous direct dispatch
        /// </summary>
        /// <returns>Incremented result</returns>
        [Benchmark(Baseline = true)]
        public int DirectSync() => this.Direct.Add(41);

        /// <summary>
        /// Measures complete generated synchronous aspect lifecycle
        /// </summary>
        /// <returns>Incremented result</returns>
        [Benchmark]
        public int GeneratedSync() => this.Generated.Add(41);

        /// <summary>
        /// Measures the existing synchronous aspect pipeline
        /// </summary>
        /// <returns>Incremented result</returns>
        [Benchmark]
        public int RegisteredSync() => this.Registered.Add(41);

        /// <summary>
        /// Measures completed direct target tasks
        /// </summary>
        /// <returns>Incremented result task</returns>
        [Benchmark]
        public Task<int> DirectCompletedTask() => this.Direct.CompletedAsync(41);

        /// <summary>
        /// Measures completed tasks with complete generated aspect lifecycle
        /// </summary>
        /// <returns>Incremented result task</returns>
        [Benchmark]
        public Task<int> GeneratedCompletedTask() => this.Generated.CompletedAsync(41);

        /// <summary>
        /// Measures completed tasks with the registered generated aspect pipeline
        /// </summary>
        /// <returns>Incremented result task</returns>
        [Benchmark]
        public Task<int> RegisteredCompletedTask() => this.Registered.CompletedAsync(41);

        /// <summary>
        /// Measures inline direct target value tasks
        /// </summary>
        /// <returns>Incremented result value task</returns>
        [Benchmark]
        public ValueTask<int> DirectCompletedValueTask() => this.Direct.CompletedValueAsync(41);

        /// <summary>
        /// Measures inline value tasks with complete generated aspect lifecycle
        /// </summary>
        /// <returns>Incremented result value task</returns>
        [Benchmark]
        public ValueTask<int> GeneratedCompletedValueTask() => this.Generated.CompletedValueAsync(41);

        /// <summary>
        /// Measures suspended direct target tasks
        /// </summary>
        /// <returns>Incremented result task after suspension</returns>
        [Benchmark]
        public Task<int> DirectYieldingTask() => this.Direct.YieldingAsync(41);

        /// <summary>
        /// Measures suspended tasks with complete generated aspect lifecycle
        /// </summary>
        /// <returns>Incremented result task after suspension</returns>
        [Benchmark]
        public Task<int> GeneratedYieldingTask() => this.Generated.YieldingAsync(41);

        /// <summary>
        /// Measures suspended direct target value tasks
        /// </summary>
        /// <returns>Incremented result value task after suspension</returns>
        [Benchmark]
        public ValueTask<int> DirectYieldingValueTask() => this.Direct.YieldingValueAsync(41);

        /// <summary>
        /// Measures suspended value tasks with complete generated aspect lifecycle
        /// </summary>
        /// <returns>Incremented result value task after suspension</returns>
        [Benchmark]
        public ValueTask<int> GeneratedYieldingValueTask() => this.Generated.YieldingValueAsync(41);
    }
}
