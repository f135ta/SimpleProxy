namespace SimpleProxy.Benchmarks
{
    using System;
    using BenchmarkDotNet.Attributes;
    using Diagnostics;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Measures enabled timing through a real proxy with an enabled logger that performs no output
    /// </summary>
    [MemoryDiagnoser]
    public class DiagnosticsStateBenchmarks
    {
        private ServiceProvider Services = null!;
        private IMeasured Target = null!;

        /// <summary>
        /// Warms the generated timing proxy before measurement
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.AddSingleton<ILoggerFactory>(new EnabledLogger());
            services.EnableSimpleProxy(options => options.AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>());
            services.AddTransientWithProxy<IMeasured, Measured>();
            this.Services = services.BuildServiceProvider();
            this.Target = this.Services.GetRequiredService<IMeasured>();
            this.Target.Read(1);
        }

        /// <summary>
        /// Releases the benchmark provider
        /// </summary>
        [GlobalCleanup]
        public void Cleanup() => this.Services.Dispose();

        /// <summary>
        /// Executes enabled timing without logger storage or formatting work
        /// </summary>
        /// <returns>Target result</returns>
        [Benchmark]
        public int EnabledTiming() => this.Target.Read(42);

        /// <summary>
        /// Selects enabled per-call operation measurement
        /// </summary>
        public interface IMeasured
        {
            /// <summary>
            /// Returns one measured value
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged input</returns>
            [Diagnostics]
            int Read(int value);
        }

        /// <summary>
        /// Supplies the measured service operation
        /// </summary>
        private sealed class Measured : IMeasured
        {
            /// <inheritdoc/>
            public int Read(int value) => value;
        }

        /// <summary>
        /// Enables generated timing events while excluding sink allocation from the state measurement
        /// </summary>
        private sealed class EnabledLogger : ILoggerFactory, ILogger
        {
            /// <inheritdoc/>
            public ILogger CreateLogger(string categoryName) => this;

            /// <inheritdoc/>
            public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException("The benchmark owns its logger");

            /// <inheritdoc/>
            public IDisposable BeginScope<TState>(TState state) where TState : notnull => null!;

            /// <inheritdoc/>
            public bool IsEnabled(LogLevel logLevel) => true;

            /// <inheritdoc/>
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
            }

            /// <inheritdoc/>
            public void Dispose()
            {
            }
        }
    }
}
