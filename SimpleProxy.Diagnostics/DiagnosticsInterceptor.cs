namespace SimpleProxy.Diagnostics
{
    using System.Diagnostics;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Measures each invocation independently and reports both successful and failed completion
    /// </summary>
    public sealed class DiagnosticsInterceptor : MethodAspect
    {
        private static readonly InvocationStateKey<long> TimestampKey = new InvocationStateKey<long>();
        private readonly ILogger Logger;

        /// <summary>
        /// Initializes operation timing with a container-owned logger factory
        /// </summary>
        /// <param name="loggerFactory">Logger factory</param>
        public DiagnosticsInterceptor(ILoggerFactory loggerFactory)
        {
            this.Logger = loggerFactory.CreateLogger<DiagnosticsInterceptor>();
        }

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (this.Logger.IsEnabled(LogLevel.Information))
            {
                invocation.SetState(TimestampKey, Stopwatch.GetTimestamp());
            }
        }

        /// <inheritdoc/>
        public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (this.Logger.IsEnabled(LogLevel.Information) && invocation.TryGetState(TimestampKey, out var started))
            {
                this.Logger.OperationMeasured(invocation.Site.TargetType.Name, invocation.Site.Name, Stopwatch.GetElapsedTime(started).TotalMilliseconds, invocation.Exception != null && !invocation.IsExceptionHandled);
            }
        }
    }
}
