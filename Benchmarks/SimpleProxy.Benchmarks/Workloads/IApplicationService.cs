namespace SimpleProxy.Benchmarks.Workloads
{
    using Microsoft.Extensions.Logging;
    using Caching;
    using Diagnostics;
    using Logging;

    /// <summary>
    /// Selects production aspects for application-level allocation measurements
    /// </summary>
    public interface IApplicationService
    {
        /// <summary>
        /// Executes logging and timing hooks without argument serialization
        /// </summary>
        /// <param name="value">Value returned unchanged</param>
        /// <returns>Supplied value</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        int Read(int value);

        /// <summary>
        /// Returns a cacheable scalar without allocating key components
        /// </summary>
        /// <returns>Stable target value</returns>
        [Cache]
        int Cached();
    }
}
