namespace SimpleProxy.Diagnostics.Extensions
{
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Defines structured invocation timing events
    /// </summary>
    internal static partial class LoggingExtensions
    {
        /// <summary>
        /// Records operation duration and failure state
        /// </summary>
        /// <param name="logger">Timing logger</param>
        /// <param name="target">Target type name</param>
        /// <param name="method">Operation name</param>
        /// <param name="milliseconds">Elapsed monotonic milliseconds</param>
        /// <param name="failed">Whether an unhandled failure remains</param>
        [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "SimpleProxy.Diagnostics | Target: {Target} | Method: {Method} | Milliseconds: {Milliseconds} | Failed: {Failed} => Measured")]
        internal static partial void OperationMeasured(this ILogger logger, string target, string method, double milliseconds, bool failed);
    }
}
