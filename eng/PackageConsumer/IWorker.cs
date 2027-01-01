namespace PackageConsumer
{
    using System.Threading.Tasks;
    using SimpleProxy.Core.Contracts;
    using SimpleProxy.Caching;
    using SimpleProxy.Diagnostics;
    using SimpleProxy.Logging;
    using SimpleProxy.UnitOfWork;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Exercises automatic generation through a package-only dependency
    /// </summary>
    internal interface IWorker
    {
        /// <summary>
        /// Doubles a validated input
        /// </summary>
        /// <param name="value">Required input number</param>
        /// <returns>Doubled number</returns>
        [Double]
        [Cache]
        [Log(LogLevel.Debug)]
        [Diagnostics]
        int Run([NotNull] int? value);

        /// <summary>
        /// Doubles a validated string length asynchronously
        /// </summary>
        /// <param name="text">Required nonempty text</param>
        /// <returns>Doubled length</returns>
        [Double]
        Task<int> RunAsync([NotEmpty] string text);

        /// <summary>
        /// Verifies the unit-of-work package supplies a registered context
        /// </summary>
        /// <param name="context">Context injected by the aspect when omitted</param>
        /// <returns>One when the aspect supplies the context</returns>
        [UnitOfWork(typeof(ProbeDbContext))]
        int CheckContext(ProbeDbContext? context = null);
    }
}
