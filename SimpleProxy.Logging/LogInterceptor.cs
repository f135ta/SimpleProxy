#nullable enable
namespace SimpleProxy.Logging
{
    using System;
    using System.Collections.Concurrent;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Logs typed operation boundaries without storing mutable invocation state
    /// </summary>
    public sealed class LogInterceptor : MethodAspect
    {
        private readonly ILoggerFactory Factory;
        private readonly ConcurrentDictionary<Type, ILogger> Loggers = new ConcurrentDictionary<Type, ILogger>();

        /// <summary>
        /// Initializes reusable operation logging
        /// </summary>
        /// <param name="loggerFactory">Container-owned logger factory</param>
        public LogInterceptor(ILoggerFactory loggerFactory)
        {
            this.Factory = loggerFactory;
        }

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            var attribute = (LogAttribute)invocation.GetOwningAttribute()!;
            this.GetLogger(invocation.Site.TargetType).OperationStarting(attribute.LoggingLevel, invocation.Site.TargetType.Name, invocation.Site.Name);
        }

        /// <inheritdoc/>
        public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            var attribute = (LogAttribute)invocation.GetOwningAttribute()!;
            this.GetLogger(invocation.Site.TargetType).OperationCompleted(attribute.LoggingLevel, invocation.Site.TargetType.Name, invocation.Site.Name);
        }

        /// <inheritdoc/>
        public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            var logger = this.GetLogger(invocation.Site.TargetType);

            if (invocation.Exception is OperationCanceledException)
            {
                logger.OperationCanceled(invocation.Site.TargetType.Name, invocation.Site.Name);
            }
            else
            {
                logger.OperationFailed(invocation.Exception!, invocation.Site.TargetType.Name, invocation.Site.Name);
            }
        }

        /// <summary>
        /// Reuses a category logger without capturing per-invocation delegates
        /// </summary>
        /// <param name="targetType">Concrete target category</param>
        /// <returns>Cached logger for the target type</returns>
        private ILogger GetLogger(Type targetType) => this.Loggers.GetOrAdd(targetType, static (type, factory) => factory.CreateLogger(type.FullName ?? type.Name), this.Factory);
    }
}
