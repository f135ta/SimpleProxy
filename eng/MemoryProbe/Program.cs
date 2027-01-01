namespace SimpleProxy.MemoryProbe
{
    using System;
    using System.Diagnostics;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Measures first provider use and retained transient proxies in one fresh process
    /// </summary>
    internal static class Program
    {
        private const int ProxyCount = 20000;

        /// <summary>
        /// Prints one structured measurement after completing correctness and collection checks
        /// </summary>
        private static void Main()
        {
            var initialAllocated = GC.GetTotalAllocatedBytes(true);
            var started = Stopwatch.GetTimestamp();
            var services = new ServiceCollection();
            services.EnableSimpleProxy(configuration => configuration.AddInterceptor<ProbeAttribute, ProbeAspect>());
            services.AddTransientWithProxy<IProbeService, ProbeService>();
            using (var provider = services.BuildServiceProvider())
            {
                var firstResult = provider.GetRequiredService<IProbeService>().Read(41);
                var firstUseMilliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                var firstUseAllocatedBytes = GC.GetTotalAllocatedBytes(true) - initialAllocated;

                if (firstResult != 42)
                {
                    throw new InvalidOperationException("First proxy returned an unexpected result");
                }

                for (var index = 0; index < 100; index++)
                {
                    provider.GetRequiredService<IProbeService>().Read(41);
                }

                var proxies = new IProbeService[ProxyCount];
                var samples = Enumerable.Range(0, 16).Select(_ => new WeakReference(null)).ToArray();
                Collect();
                var baselineBytes = GC.GetTotalMemory(true);
                var allocatedBeforeBatch = GC.GetTotalAllocatedBytes(true);
                var checksum = Fill(provider, proxies, samples);
                var batchAllocatedBytes = GC.GetTotalAllocatedBytes(true) - allocatedBeforeBatch;
                Collect();
                var liveProxyBytes = GC.GetTotalMemory(true) - baselineBytes;
                GC.KeepAlive(proxies);
                Array.Clear(proxies);
                Collect();
                var releasedProxyBytes = GC.GetTotalMemory(true) - baselineBytes;
                var retainedSamples = samples.Count(sample => sample.IsAlive);
                GC.KeepAlive(provider);
                GC.KeepAlive(proxies);
                Console.WriteLine(JsonSerializer.Serialize(new
                {
#if BASELINE
                    Variant = "baseline",
#else
                    Variant = "refreshed",
#endif
                    FirstUseMilliseconds = firstUseMilliseconds,
                    FirstUseAllocatedBytes = firstUseAllocatedBytes,
                    Count = ProxyCount,
                    BatchAllocatedBytes = batchAllocatedBytes,
                    LiveProxyBytes = liveProxyBytes,
                    ReleasedProxyBytes = releasedProxyBytes,
                    RetainedSamples = retainedSamples,
                    Checksum = checksum
                }));

                if (checksum != ProxyCount * 42 || retainedSamples != 0)
                {
                    throw new InvalidOperationException("Transient proxy correctness or collection check failed");
                }
            }
        }

        /// <summary>
        /// Creates strong and weak proxy references outside the measurement caller's local lifetime
        /// </summary>
        /// <param name="provider">Live dependency provider</param>
        /// <param name="proxies">Storage retaining each proxy until explicitly cleared</param>
        /// <param name="samples">Weak sample references used to detect container retention</param>
        /// <returns>Sum proving every generated proxy executed its target</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Fill(IServiceProvider provider, IProbeService[] proxies, WeakReference[] samples)
        {
            var checksum = 0;
            for (var index = 0; index < proxies.Length; index++)
            {
                var proxy = provider.GetRequiredService<IProbeService>();
                proxies[index] = proxy;
                checksum += proxy.Read(41);

                if (index < samples.Length)
                {
                    samples[index].Target = proxy;
                }
            }

            return checksum;
        }

        /// <summary>
        /// Completes pending finalizers and collects unreachable managed objects before retained-size sampling
        /// </summary>
        private static void Collect()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}
