namespace SimpleProxy.Benchmarks
{
    using BenchmarkDotNet.Attributes;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Workloads;

    /// <summary>
    /// Measures realistic service shapes with validation, counters and result policies
    /// </summary>
    [MemoryDiagnoser]
    public class CompositeBenchmarks
    {
#pragma warning disable CA1859 // Match interface dispatch in direct and proxied benchmark calls
        private readonly ISmallBusinessService Direct = new BusinessService();
#pragma warning restore CA1859
        private ServiceProvider Services;
        private ISmallBusinessService Proxy;

        /// <summary>
        /// Gets or sets the generated interface size
        /// </summary>
        [Params(BusinessShape.Small, BusinessShape.Medium, BusinessShape.Large)]
        // BenchmarkDotNet sets this parameter through reflection before each workload
        // ReSharper disable once MemberCanBePrivate.Global
        // ReSharper disable once PropertyCanBeMadeInitOnly.Global
        public BusinessShape Shape { get; set; }

        /// <summary>
        /// Gets or sets the number of independently activated aspects
        /// </summary>
        [Params(1, 3)]
        // BenchmarkDotNet sets this parameter through reflection before each workload
        // ReSharper disable once MemberCanBePrivate.Global
        // ReSharper disable once PropertyCanBeMadeInitOnly.Global
        public int Aspects { get; set; }

        /// <summary>
        /// Initializes all service methods and warms business operations before timing
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            this.Services = CreateServices(this.Aspects);
            this.Proxy = this.CreateProxy();
            var expected = this.Direct.GetBalance(42) + (this.Aspects == 3 ? 1 : 0);

            if (this.Proxy.GetBalance(42) != expected)
            {
                throw new InvalidOperationException("Composite proxy returned an incorrect business result");
            }
        }

        /// <summary>
        /// Releases the provider after the workload finishes
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            this.Services.Dispose();
        }

        /// <summary>
        /// Measures an unproxied business calculation
        /// </summary>
        /// <returns>Calculated value</returns>
        [Benchmark(Baseline = true)]
        public int DirectSync() => this.Direct.GetBalance(42);

        /// <summary>
        /// Measures validation and optional metric/result-policy hooks
        /// </summary>
        /// <returns>Calculated and transformed value</returns>
        [Benchmark]
        public int ProxiedSync() => this.Proxy.GetBalance(42);

        /// <summary>
        /// Measures task completion including optional logical-result transformation
        /// </summary>
        /// <returns>Calculated value after the entire lifecycle</returns>
        [Benchmark]
        public Task<int> CompletedTask() => this.Proxy.GetBalanceAsync(42);

        /// <summary>
        /// Measures value-task completion with the same business hooks
        /// </summary>
        /// <returns>Calculated value after the entire lifecycle</returns>
        [Benchmark]
        public ValueTask<int> CompletedValueTask() => this.Proxy.GetCreditAsync(42);

        /// <summary>
        /// Exercises every generated operation in the selected service contract
        /// </summary>
        /// <returns>Checksum covering all synchronous and completed asynchronous results</returns>
        [Benchmark]
        public async ValueTask<int> MixedOperations()
        {
            // This workload deliberately exercises synchronous calls alongside asynchronous calls
            // ReSharper disable MethodHasAsyncOverload
            var total = unchecked(this.Proxy.GetBalance(42) + this.Proxy.GetCredit(42));

            // ReSharper restore MethodHasAsyncOverload
            total = unchecked(total + await this.Proxy.GetBalanceAsync(42).ConfigureAwait(false));
            total = unchecked(total + await this.Proxy.GetCreditAsync(42).ConfigureAwait(false));

            if (this.Shape != BusinessShape.Small)
            {
                var medium = (IMediumBusinessService)this.Proxy;
                total = unchecked(total + medium.GetInvoiceTotal(42));
                total = unchecked(total + medium.GetOpenOrders(42));
                total = unchecked(total + medium.GetDiscount(42));
                total = unchecked(total + medium.GetLoyaltyPoints(42));
                total = unchecked(total + medium.GetTax(42));
                total = unchecked(total + medium.GetShipping(42));
                total = unchecked(total + medium.GetPayments(42));
                total = unchecked(total + medium.GetRisk(42));
            }

            if (this.Shape == BusinessShape.Large)
            {
                var large = (ILargeBusinessService)this.Proxy;
                total = unchecked(total + large.GetRefunds(42));
                total = unchecked(total + large.GetReservations(42));
                total = unchecked(total + large.GetAvailableStock(42));
                total = unchecked(total + large.GetPendingOrders(42));
                total = unchecked(total + large.GetRevenue(42));
                total = unchecked(total + large.GetMargin(42));
                total = unchecked(total + large.GetForecast(42));
                total = unchecked(total + large.GetCapacity(42));
                total = unchecked(total + large.GetBacklog(42));
                total = unchecked(total + large.GetReturns(42));
                total = unchecked(total + large.GetTurnover(42));
                total = unchecked(total + large.GetExposure(42));
                total = unchecked(total + large.GetSettlement(42));
                total = unchecked(total + large.GetAllocation(42));
                total = unchecked(total + large.GetOutstanding(42));
                total = unchecked(total + large.GetLimit(42));
                total = unchecked(total + large.GetUsage(42));
                total = unchecked(total + large.GetAllowance(42));
                total = unchecked(total + large.GetCommission(42));
                total = unchecked(total + large.GetAdjustment(42));
            }

            return total;
        }

        /// <summary>
        /// Measures complete target/proxy/aspect construction for a warmed service shape
        /// </summary>
        /// <returns>Fresh non-disposable transient proxy</returns>
        [Benchmark]
        public ISmallBusinessService CreateWarm() => this.CreateProxy();

        /// <summary>
        /// Prints retained-memory measurements without mixing collections into throughput timing
        /// </summary>
        public static void MeasureRetention()
        {
            foreach (var shape in new[] { BusinessShape.Small, BusinessShape.Medium, BusinessShape.Large })
            {
                foreach (var aspects in new[] { 1, 3 })
                {
                    var benchmark = new CompositeBenchmarks
                    {
                        Shape = shape,
                        Aspects = aspects
                    };
                    benchmark.Setup();
                    try
                    {
                        for (var index = 0; index < 100; index++)
                        {
                            benchmark.CreateProxy();
                        }

                        var proxies = new ISmallBusinessService[10000];
                        var samples = Enumerable.Range(0, 16).Select(_ => new WeakReference(null)).ToArray();
                        Collect();
                        var before = GC.GetTotalMemory(true);
                        var allocatedBefore = GC.GetTotalAllocatedBytes(true);
                        Fill(benchmark, proxies, samples);
                        var allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
                        Collect();
                        var held = GC.GetTotalMemory(true) - before;
                        GC.KeepAlive(proxies);
                        Array.Clear(proxies);
                        Collect();
                        var released = GC.GetTotalMemory(true) - before;
                        var alive = samples.Count(sample => sample.IsAlive);
                        GC.KeepAlive(benchmark.Services);
                        Console.WriteLine(JsonSerializer.Serialize(new
                        {
                            Shape = shape.ToString(),
                            Aspects = aspects,
                            Count = proxies.Length,
                            Allocated = allocated,
                            Held = held,
                            Released = released,
                            Alive = alive
                        }));

                        if (alive != 0)
                        {
                            throw new InvalidOperationException("Composite proxies remained reachable after release");
                        }
                    }
                    finally
                    {
                        benchmark.Cleanup();
                    }
                }
            }
        }

        /// <summary>
        /// Creates a provider with unused mappings registered before active aspects
        /// </summary>
        /// <param name="aspects">Active aspect count</param>
        /// <returns>Provider owning configuration and aspect dependencies</returns>
        private static ServiceProvider CreateServices(int aspects)
        {
            var services = new ServiceCollection();
            services.EnableSimpleProxy(configuration =>
            {
                configuration.AddAspect<UnusedAttribute<int>, UnusedAspect<int>>();
                configuration.AddAspect<UnusedAttribute<string>, UnusedAspect<string>>();
                configuration.AddAspect<UnusedAttribute<double>, UnusedAspect<double>>();
                configuration.AddAspect<UnusedAttribute<long>, UnusedAspect<long>>();
                configuration.AddAspect<UnusedAttribute<decimal>, UnusedAspect<decimal>>();
                configuration.AddAspect<UnusedAttribute<Guid>, UnusedAspect<Guid>>();
                configuration.AddAspect<UnusedAttribute<DateTime>, UnusedAspect<DateTime>>();
                configuration.AddAspect<UnusedAttribute<DateOnly>, UnusedAspect<DateOnly>>();
                configuration.AddGlobalAspect<ValidationAspect>();

                if (aspects == 3)
                {
                    configuration.AddGlobalAspect<CounterAspect>();
                    configuration.AddGlobalAspect<ResultAspect>();
                }
            });
            services.AddTransientWithProxy<ISmallBusinessService, BusinessService>();
            services.AddTransientWithProxy<IMediumBusinessService, BusinessService>();
            services.AddTransientWithProxy<ILargeBusinessService, BusinessService>();
            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Selects the actual generated interface contract for this measurement
        /// </summary>
        /// <returns>Fresh proxy implementing the requested service shape</returns>
        private ISmallBusinessService CreateProxy()
        {
            return this.Shape switch
            {
                BusinessShape.Small => this.Services.GetRequiredService<ISmallBusinessService>(),
                BusinessShape.Medium => this.Services.GetRequiredService<IMediumBusinessService>(),
                BusinessShape.Large => this.Services.GetRequiredService<ILargeBusinessService>(),
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        /// <summary>
        /// Initializes proxies outside the measurement caller's local lifetime
        /// </summary>
        /// <param name="benchmark">Provider and shape selection</param>
        /// <param name="proxies">Strong references retained through collection</param>
        /// <param name="samples">Weak samples used to detect retention</param>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Fill(CompositeBenchmarks benchmark, ISmallBusinessService[] proxies, WeakReference[] samples)
        {
            for (var index = 0; index < proxies.Length; index++)
            {
                proxies[index] = benchmark.CreateProxy();

                if (index < samples.Length)
                {
                    samples[index].Target = proxies[index];
                }
            }
        }

        /// <summary>
        /// Completes collection before managed retained-size sampling
        /// </summary>
        private static void Collect()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        /// <summary>
        /// Validates the customer identifier without boxing
        /// </summary>
        private sealed class ValidationAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                if (invocation.GetParameterValue<int>(0) <= 0)
                {
                    throw new ArgumentOutOfRangeException(invocation.Site.Parameters[0].Name);
                }
            }
        }

        /// <summary>
        /// Maintains a thread-safe proxy-local business-operation counter
        /// </summary>
        private sealed class CounterAspect : MethodAspect
        {
            private long Calls;

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                Interlocked.Increment(ref this.Calls);
            }
        }

        /// <summary>
        /// Applies an integer result policy across synchronous and asynchronous operations
        /// </summary>
        private sealed class ResultAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) + 1);
            }
        }

        /// <summary>
        /// Represents unrelated feature registrations in a larger application
        /// </summary>
        /// <typeparam name="T">Distinct registration identity</typeparam>
        [AttributeUsage(AttributeTargets.Method)]
        // This type is only a registration discriminator and must never be instantiated
        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class UnusedAttribute<T> : Attribute
        {
        }

        /// <summary>
        /// Remains unactivated because no operation selects its annotation
        /// </summary>
        /// <typeparam name="T">Distinct registration identity</typeparam>
        private sealed class UnusedAspect<T> : MethodAspect
        {
        }
    }
}
