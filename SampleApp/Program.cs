namespace SampleApp
{
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using SimpleProxy.Caching;
    using SimpleProxy.Diagnostics;
    using SimpleProxy.Extensions;
    using SimpleProxy.Logging;
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Runs interface-selected logging, diagnostics, caching and parameter validation
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Executes the generated proxy sample and verifies its observable results
        /// </summary>
        /// <returns>Completion after the sample and resource cleanup</returns>
        private static async Task Main()
        {
            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddSimpleConsole().SetMinimumLevel(LogLevel.Debug));
            services.EnableSimpleProxy(configuration => configuration
                .AddInterceptor<LogAttribute, LogInterceptor>()
                .AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>()
                .AddInterceptor<CacheAttribute, CacheInterceptor>());

            services.AddScopedWithProxy<ITestClass, TestClass>();

            await using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            {
                using (var scope = provider.CreateScope())
                {
                    var example = scope.ServiceProvider.GetRequiredService<ITestClass>();
                    var first = example.GetNext();
                    var cached = example.GetNext();
                    var length = await example.GetLengthAsync("SimpleProxy");
                    var valueLength = await example.GetLengthValueAsync("SimpleProxy");

                    if (first != 1 || cached != first || length != 11 || valueLength != length)
                    {
                        throw new InvalidOperationException("Generated proxy sample returned unexpected results");
                    }

                    try
                    {
                        await example.GetLengthAsync(string.Empty);
                        throw new InvalidOperationException("Parameter validation did not reject empty text");
                    }
                    catch (ArgumentException)
                    {
                        Console.WriteLine("Empty text rejected by interface parameter contract");
                    }

                    Console.WriteLine($"Sample passed: cached counter {cached}, Task length {length}, ValueTask length {valueLength}");
                }
            }
        }
    }
}
