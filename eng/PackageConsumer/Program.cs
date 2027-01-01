namespace PackageConsumer
{
    using System;
    using System.Threading.Tasks;
    using Microsoft.Extensions.DependencyInjection;
    using SimpleProxy.Extensions;
    using SimpleProxy.Caching;
    using SimpleProxy.Diagnostics;
    using SimpleProxy.Logging;
    using SimpleProxy.UnitOfWork;
    using SimpleProxy.UnitOfWork.Interfaces;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// Checks the packaged generator and runtime without analyzer project references
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Verifies synchronous, asynchronous and contract behaviour through a package reference
        /// </summary>
        /// <returns>Completion after package-consumer checks</returns>
        private static async Task Main()
        {
            var services = new ServiceCollection();
            services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            services.AddScoped<ProbeDbContext>();
            services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.EnableSimpleProxy(configuration => configuration
                .AddInterceptor<DoubleAttribute, DoubleAspect>()
                .AddInterceptor<CacheAttribute, CacheInterceptor>()
                .AddInterceptor<LogAttribute, LogInterceptor>()
                .AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>()
                .AddInterceptor<UnitOfWorkAttribute, UnitOfWorkInterceptor>());
            services.AddScopedWithProxy<IWorker, Worker>();
            await using (var provider = services.BuildServiceProvider())
            await using (var scope = provider.CreateAsyncScope())
            {
                var worker = scope.ServiceProvider.GetRequiredService<IWorker>();

                if (worker.Run(5) != 10 || worker.Run(5) != 10 || Worker.SyncCalls != 1 || await worker.RunAsync("abc") != 6 || worker.CheckContext() != 1)
                {
                    throw new InvalidOperationException("Packaged aspects, caching or context injection returned unexpected results");
                }

                try
                {
                    await worker.RunAsync(string.Empty);
                    throw new InvalidOperationException("Packaged parameter contracts did not run");
                }
                catch (ArgumentException)
                {
                }
            }

            Console.WriteLine("All five package consumer checks passed");
        }
    }
}
