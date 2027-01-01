namespace SimpleProxy.Tests.DependencyInjection
{
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Records metadata and service resolution for intercepted test calls
    /// </summary>
    public sealed class TrackInterceptor : MethodAspect
    {
        private readonly CallRecorder Calls;

        /// <summary>
        /// Initializes the recording interceptor
        /// </summary>
        /// <param name="calls">Recorder owned by the test container</param>
        public TrackInterceptor(CallRecorder calls)
        {
            this.Calls = calls;
        }

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> context)
        {
            this.Calls.Before++;
            this.Calls.Marker = context.GetServiceProvider().GetRequiredService<ScopeMarker>();
            this.Calls.AttributeName = (context.GetAttributeFromMethod<TrackAttribute>() ?? throw new System.InvalidOperationException("The tracking aspect requires its method annotation")).Name;
        }

        /// <inheritdoc/>
        public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> context)
        {
            this.Calls.After++;
        }
    }
}
