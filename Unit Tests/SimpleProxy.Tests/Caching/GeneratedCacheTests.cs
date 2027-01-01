#nullable enable

namespace SimpleProxy.Tests.Caching
{
    using SimpleProxy.Caching;
    using Configuration;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies bounded argument-aware caching through registered generated proxies
    /// </summary>
    public sealed class GeneratedCacheTests
    {
        /// <summary>
        /// Verifies the compiled readonly cache observer does not materialize defensive invocation copies
        /// </summary>
        [Test]
        public void Given_ReadonlyCacheObserver_When_Compiled_Should_AvoidDefensiveContextLocals()
        {
            var observer = typeof(CacheInterceptor).GetMethod(nameof(CacheInterceptor.TargetCompleted))!;
            var locals = observer.GetMethodBody()!.LocalVariables;
            Assert.That(locals.Any(local => local.LocalType.IsGenericType && local.LocalType.GetGenericTypeDefinition() == typeof(InvocationContext<,>)), Is.False);
        }

        /// <summary>
        /// Verifies different arguments and overloaded methods cannot reuse the wrong result
        /// </summary>
        [Test]
        public void Given_ArgumentsAndOverloads_When_Read_Should_CacheExactOperationAndValues()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Read(1), Is.EqualTo(2));
                Assert.That(fixture.Proxy.Read(2), Is.EqualTo(3));
                Assert.That(fixture.Proxy.Read("1"), Is.EqualTo("1!"));
                Assert.That(fixture.Proxy.Read(1), Is.EqualTo(2));
                Assert.That(fixture.State.Calls, Is.EqualTo(3));
            }
        }

        /// <summary>
        /// Verifies cached null is a hit rather than a missing entry
        /// </summary>
        [Test]
        public void Given_NullResult_When_ReadAgain_Should_ReturnCachedNull()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Null(1), Is.Null);
                Assert.That(fixture.Proxy.Null(1), Is.Null);
                Assert.That(fixture.State.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies cache hits do not extend absolute expiry
        /// </summary>
        [Test]
        public void Given_AbsoluteExpiry_When_ClockAdvances_Should_ExpireWithoutSlidingOnHits()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Expiring(1);
                fixture.Clock.Advance(TimeSpan.FromMilliseconds(60));
                fixture.Proxy.Expiring(1);
                Assert.That(fixture.State.Calls, Is.EqualTo(1));
                fixture.Clock.Advance(TimeSpan.FromMilliseconds(40));
                fixture.Proxy.Expiring(1);
                Assert.That(fixture.State.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies bounded cache eviction keeps recently read values and releases the least recent key
        /// </summary>
        [Test]
        public void Given_BoundedCache_When_CapacityExceeded_Should_EvictLeastRecentlyUsedKey()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Bounded(1);
                fixture.Proxy.Bounded(2);
                fixture.Proxy.Bounded(1);
                fixture.Proxy.Bounded(3);
                fixture.Proxy.Bounded(1);
                Assert.That(fixture.State.Calls, Is.EqualTo(3));
                fixture.Proxy.Bounded(2);
                Assert.That(fixture.State.Calls, Is.EqualTo(4));
            }
        }

        /// <summary>
        /// Verifies generic type instantiations have separate result identities
        /// </summary>
        [Test]
        public void Given_GenericOperation_When_TypeChanges_Should_KeepSeparateClosedMethodCaches()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.GenericType<int>(1), Is.EqualTo("Int32"));
                Assert.That(fixture.Proxy.GenericType<string>(1), Is.EqualTo("String"));
                Assert.That(fixture.Proxy.GenericType<int>(1), Is.EqualTo("Int32"));
                Assert.That(fixture.State.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies a shared aspect cannot leak results between proxy instances
        /// </summary>
        [Test]
        public void Given_SharedCacheAspect_When_ProxyChanges_Should_IsolateResultPartitions()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Read(1);
                var configuration = fixture.Services.GetRequiredService<SimpleProxyConfiguration>();
                var second = Proxy.Create<ICacheContract>(new CacheTarget(fixture.State), fixture.Services, configuration);
                second.Read(1);
                Assert.That(fixture.State.Calls, Is.EqualTo(2));
                ((IDisposable)second).Dispose();
            }
        }

        /// <summary>
        /// Verifies canceled callers do not receive a cached success or invoke the target
        /// </summary>
        /// <returns>Completion after cache and cancellation assertions</returns>
        [Test]
        public async Task Given_CachedSuccess_When_CallerCanceled_Should_PreserveCancellation()
        {
            using (var fixture = new Fixture())
            {
                using (var cancellation = new CancellationTokenSource())
                {
                    Assert.That(await fixture.Proxy.ReadAsync(1, CancellationToken.None), Is.EqualTo(2));
                    // Cancellation must run inline before the test observes the pending operation
                    // ReSharper disable once MethodHasAsyncOverload
                    cancellation.Cancel();
                    var pending = fixture.Proxy.ReadAsync(1, cancellation.Token);
                    try
                    {
                        await pending;
                        Assert.Fail("Canceled cache lookup returned success");
                    }
                    catch (OperationCanceledException failure)
                    {
                        Assert.That(failure.CancellationToken, Is.EqualTo(cancellation.Token));
                    }

                    Assert.That(pending.IsCanceled, Is.True);
                    Assert.That(fixture.State.Calls, Is.EqualTo(1));
                }
            }
        }

        /// <summary>
        /// Verifies failed target operations never create cache entries
        /// </summary>
        /// <returns>Completion after both failure assertions</returns>
        [Test]
        public async Task Given_FailedOperation_When_Retried_Should_InvokeTargetAgain()
        {
            using (var fixture = new Fixture())
            {
                for (var index = 0; index < 2; index++)
                {
                    try
                    {
                        await fixture.Proxy.FailAsync(1);
                        Assert.Fail("Failed target returned success");
                    }
                    catch (InvalidOperationException failure)
                    {
                        Assert.That(failure.Message, Is.EqualTo("Cache target failure"));
                    }
                }

                Assert.That(fixture.State.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies concurrent misses may execute independently and produce a valid shared completed entry
        /// </summary>
        /// <returns>Completion after opening the target gate and reading the resulting entry</returns>
        [Test]
        public async Task Given_ConcurrentMisses_When_TargetsComplete_Should_CacheSuccessfulResultSafely()
        {
            using (var fixture = new Fixture())
            {
                var first = fixture.Proxy.SlowAsync(1);
                var second = fixture.Proxy.SlowAsync(1);
                Assert.That(fixture.State.Calls, Is.EqualTo(2));
                fixture.State.Gate.SetResult();
                Assert.That(await first, Is.EqualTo(2));
                Assert.That(await second, Is.EqualTo(2));
                Assert.That(await fixture.Proxy.SlowAsync(1), Is.EqualTo(2));
                Assert.That(fixture.State.Calls, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies value-equal scalars with observably different representations cannot collide
        /// </summary>
        [Test]
        public void Given_ObservableScalarRepresentations_When_ValuesCompareEqual_Should_KeepDistinctKeys()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Floating(0.0), Is.EqualTo(0L));
                Assert.That(fixture.Proxy.Floating(-0.0), Is.EqualTo(long.MinValue));
                Assert.That(fixture.Proxy.DecimalFlags(1m), Is.EqualTo(0));
                Assert.That(fixture.Proxy.DecimalFlags(1.00m), Is.EqualTo(2 << 16));
                var utc = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                Assert.That(fixture.Proxy.DateKind(utc), Is.EqualTo(DateTimeKind.Utc));
                Assert.That(fixture.Proxy.DateKind(DateTime.SpecifyKind(utc, DateTimeKind.Unspecified)), Is.EqualTo(DateTimeKind.Unspecified));
                var offset = new DateTimeOffset(utc);
                Assert.That(fixture.Proxy.OffsetMinutes(offset), Is.Zero);
                Assert.That(fixture.Proxy.OffsetMinutes(offset.ToOffset(TimeSpan.FromHours(1))), Is.EqualTo(60));
                Assert.That(fixture.State.Calls, Is.EqualTo(8));
            }
        }

        /// <summary>
        /// Verifies warmed no-argument cache hits allocate no argument arrays or result storage
        /// </summary>
        [Test]
        public void Given_NoArgumentCache_When_Warmed_Should_HitWithoutManagedAllocations()
        {
            using (var fixture = new Fixture())
            {
                for (var index = 0; index < 5000; index++)
                {
                    fixture.Proxy.Constant();
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                var sum = 0;
                for (var index = 0; index < 10000; index++)
                {
                    sum += fixture.Proxy.Constant();
                }

                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.That(sum, Is.EqualTo(12340000));
                Assert.That(allocated, Is.Zero);
                Assert.That(fixture.State.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Owns a generated cache proxy and deterministic time source
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            /// <summary>
            /// Configures a shared cache aspect to expose proxy partitioning errors
            /// </summary>
            public Fixture()
            {
                this.State = new CacheState();
                this.Clock = new ManualClock();
                var services = new ServiceCollection().AddSingleton(this.State).AddSingleton<TimeProvider>(this.Clock).AddSingleton<CacheInterceptor>();
                services.EnableSimpleProxy(configuration => configuration.AddInterceptor<CacheAttribute, CacheInterceptor>());
                services.AddTransientWithProxy<ICacheContract, CacheTarget>();
                this.Services = services.BuildServiceProvider();
                this.Proxy = this.Services.GetRequiredService<ICacheContract>();
            }

            /// <summary>
            /// Gets the current container
            /// </summary>
            public ServiceProvider Services { get; }

            /// <summary>
            /// Gets the generated caching proxy
            /// </summary>
            public ICacheContract Proxy { get; }

            /// <summary>
            /// Gets target call observations
            /// </summary>
            public CacheState State { get; }

            /// <summary>
            /// Gets controllable monotonic time
            /// </summary>
            public ManualClock Clock { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                this.Services.Dispose();
            }
        }

        /// <summary>
        /// Supplies monotonic timestamps without sleeps or external clock dependencies
        /// </summary>
        private sealed class ManualClock : TimeProvider
        {
            private long Timestamp;

            /// <inheritdoc/>
            public override long TimestampFrequency => TimeSpan.TicksPerSecond;

            /// <inheritdoc/>
            public override long GetTimestamp() => Interlocked.Read(ref this.Timestamp);

            /// <summary>
            /// Advances monotonic time deterministically
            /// </summary>
            /// <param name="elapsed">Elapsed test duration</param>
            public void Advance(TimeSpan elapsed)
            {
                Interlocked.Add(ref this.Timestamp, elapsed.Ticks);
            }
        }

        /// <summary>
        /// Counts target executions and controls suspended results
        /// </summary>
        private sealed class CacheState
        {
            public int Calls;
            public readonly TaskCompletionSource Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        /// <summary>
        /// Provides deterministic cached results without hiding duplicate target execution
        /// </summary>
        private sealed class CacheTarget : ICacheContract
        {
            private readonly CacheState State;

            /// <summary>
            /// Initializes target execution observations
            /// </summary>
            /// <param name="state">Call counter and suspension gate</param>
            public CacheTarget(CacheState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public int Constant()
            {
                Interlocked.Increment(ref this.State.Calls);
                return 1234;
            }

            /// <inheritdoc/>
            public long Floating(double value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return BitConverter.DoubleToInt64Bits(value);
            }

            /// <inheritdoc/>
            public int DecimalFlags(decimal value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return decimal.GetBits(value)[3];
            }

            /// <inheritdoc/>
            public DateTimeKind DateKind(DateTime value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return value.Kind;
            }

            /// <inheritdoc/>
            public int OffsetMinutes(DateTimeOffset value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return (int)value.Offset.TotalMinutes;
            }

            /// <inheritdoc/>
            public int Read(int value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return value + 1;
            }

            /// <inheritdoc/>
            public string Read(string value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return value + "!";
            }

            /// <inheritdoc/>
            public string? Null(int value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return null;
            }

            /// <inheritdoc/>
            public int Expiring(int value) => this.Read(value);

            /// <inheritdoc/>
            public int Bounded(int value) => this.Read(value);

            /// <inheritdoc/>
            public string GenericType<T>(int value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return typeof(T).Name;
            }

            /// <inheritdoc/>
            public Task<int> FailAsync(int value)
            {
                Interlocked.Increment(ref this.State.Calls);
                return Task.FromException<int>(new InvalidOperationException("Cache target failure"));
            }

            /// <inheritdoc/>
            public Task<int> ReadAsync(int value, CancellationToken cancellationToken) => Task.FromResult(this.Read(value));

            /// <inheritdoc/>
            public async Task<int> SlowAsync(int value)
            {
                var result = this.Read(value);
                await this.State.Gate.Task.ConfigureAwait(false);
                return result;
            }
        }
    }
}
