namespace SampleApp
{
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using SimpleProxy.Caching;
    using SimpleProxy.Core.Contracts;
    using SimpleProxy.Diagnostics;
    using SimpleProxy.Logging;

    /// <summary>
    /// Selects aspects on interface declarations without annotating target implementation
    /// </summary>
    internal interface ITestClass
    {
        /// <summary>
        /// Returns a counter cached within the resolved proxy
        /// </summary>
        /// <returns>First generated counter value until cache expiry</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        [Cache(MillisecondsToExpire = 60000)]
        int GetNext();

        /// <summary>
        /// Computes the length of required text through a task operation
        /// </summary>
        /// <param name="text">Nonempty text to measure</param>
        /// <returns>Text length</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        Task<int> GetLengthAsync([NotEmpty] string text);

        /// <summary>
        /// Computes the length of required text through a value-task operation
        /// </summary>
        /// <param name="text">Nonempty text to measure</param>
        /// <returns>Text length</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        ValueTask<int> GetLengthValueAsync([NotEmpty] string text);
    }
}
