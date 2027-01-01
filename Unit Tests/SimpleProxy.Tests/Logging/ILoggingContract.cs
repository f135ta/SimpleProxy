namespace SimpleProxy.Tests.Logging
{
    using System.Threading;
    using System.Threading.Tasks;
    using Diagnostics;
    using SimpleProxy.Logging;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Exercises structured logging and diagnostics around generated calls
    /// </summary>
    internal interface ILoggingContract
    {
        /// <summary>
        /// Returns an input number
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Unchanged number</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        int Echo(int value);

        /// <summary>
        /// Throws a known failure
        /// </summary>
        /// <returns>No successful result</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        int Fail();

        /// <summary>
        /// Awaits a controlled target operation
        /// </summary>
        /// <param name="pending">Target operation</param>
        /// <returns>Target result after completion</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        Task<int> AwaitAsync(Task<int> pending);

        /// <summary>
        /// Returns a canceled target task
        /// </summary>
        /// <param name="cancellationToken">Canceled operation token</param>
        /// <returns>Canceled task</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        Task<int> CancelAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Returns text without logging argument contents
        /// </summary>
        /// <param name="text">Caller text</param>
        /// <returns>Unchanged text</returns>
        [Log(LogLevel.Debug)]
        [Diagnostics]
        string Text(string text);
    }
}
