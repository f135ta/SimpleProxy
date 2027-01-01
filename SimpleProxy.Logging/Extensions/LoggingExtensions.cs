namespace SimpleProxy.Logging.Extensions
{
    using System;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Defines structured operation events without formatting argument values
    /// </summary>
    internal static partial class LoggingExtensions
    {
        /// <summary>
        /// Records operation entry
        /// </summary>
        /// <param name="logger">Category logger</param>
        /// <param name="level">Configured detail level</param>
        /// <param name="target">Target type name</param>
        /// <param name="method">Operation name</param>
        [LoggerMessage(EventId = 1, Message = "SimpleProxy | Target: {Target} | Method: {Method} => Starting")]
        internal static partial void OperationStarting(this ILogger logger, LogLevel level, string target, string method);

        /// <summary>
        /// Records successful completion
        /// </summary>
        /// <param name="logger">Category logger</param>
        /// <param name="level">Configured detail level</param>
        /// <param name="target">Target type name</param>
        /// <param name="method">Operation name</param>
        [LoggerMessage(EventId = 2, Message = "SimpleProxy | Target: {Target} | Method: {Method} => Completed")]
        internal static partial void OperationCompleted(this ILogger logger, LogLevel level, string target, string method);

        /// <summary>
        /// Records an operational failure with its original exception
        /// </summary>
        /// <param name="logger">Category logger</param>
        /// <param name="exception">Original or translated failure</param>
        /// <param name="target">Target type name</param>
        /// <param name="method">Operation name</param>
        [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "SimpleProxy | Target: {Target} | Method: {Method} => Failed")]
        internal static partial void OperationFailed(this ILogger logger, Exception exception, string target, string method);

        /// <summary>
        /// Records expected cancellation without reporting an operational error
        /// </summary>
        /// <param name="logger">Category logger</param>
        /// <param name="target">Target type name</param>
        /// <param name="method">Operation name</param>
        [LoggerMessage(EventId = 4, Level = LogLevel.Debug, Message = "SimpleProxy | Target: {Target} | Method: {Method} => Canceled")]
        internal static partial void OperationCanceled(this ILogger logger, string target, string method);
    }
}
