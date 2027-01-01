#nullable enable
namespace SimpleProxy.Diagnostics
{
    using System;
    using System.Diagnostics;
    using Core.Aop;
    using Core.Aop.Interfaces;

    /// <summary>
    /// Emits service activities only when listeners request them, without capturing arguments or results
    /// </summary>
    public sealed class TracingInterceptor : MethodAspect, ITargetInvocationObserver
    {
        /// <summary>
        /// Identifies the activity source to subscribe to from tracing instrumentation
        /// </summary>
        public const string ActivitySourceName = "SimpleProxy";
        private static readonly ActivitySource Source = new ActivitySource(ActivitySourceName);
        private static readonly InvocationStateKey<TraceState> ActivityKey = new InvocationStateKey<TraceState>();

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (invocation.TryGetState(ActivityKey, out _) || !Source.HasListeners())
            {
                return;
            }

            var activity = Source.StartActivity(invocation.Site.Name);

            if (activity == null)
            {
                return;
            }

            invocation.SetState(ActivityKey, new TraceState(activity, activity.Parent));
            Activity.Current = activity.Parent;

            if (activity.IsAllDataRequested)
            {
                activity.SetTag("code.function.name", invocation.Site.Name);
                activity.SetTag("code.namespace", invocation.Site.TargetType.FullName);
            }
        }

        /// <inheritdoc/>
        public void TargetStarting<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            if (invocation.TryGetState(ActivityKey, out var state) && !ReferenceEquals(Activity.Current, state.Activity))
            {
                invocation.SetState(ActivityKey, new TraceState(state.Activity, Activity.Current));
                Activity.Current = state.Activity;
            }
        }

        /// <inheritdoc/>
        public void TargetReturned<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            if (invocation.TryGetState(ActivityKey, out var state))
            {
                Activity.Current = state.Previous;
            }
        }

        /// <inheritdoc/>
        public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (!invocation.TryGetState(ActivityKey, out var state))
            {
                return;
            }

            var activity = state.Activity;
            try
            {
                if (invocation.Exception is OperationCanceledException)
                {
                    activity.SetTag("operation.canceled", true);
                }
                else if (invocation.Exception != null && !invocation.IsExceptionHandled)
                {
                    activity.SetStatus(ActivityStatusCode.Error);
                    activity.SetTag("error.type", invocation.Exception.GetType().FullName);
                }
            }
            finally
            {
                activity.Dispose();
            }
        }

        /// <summary>
        /// Retains the operation activity and the ambient scope restored when target invocation returns
        /// </summary>
        private readonly struct TraceState
        {
            internal readonly Activity Activity;
            internal readonly Activity? Previous;

            /// <summary>
            /// Captures an activity and its enclosing ambient scope
            /// </summary>
            /// <param name="activity">Owned operation activity</param>
            /// <param name="previous">Caller activity to restore</param>
            internal TraceState(Activity activity, Activity? previous)
            {
                this.Activity = activity;
                this.Previous = previous;
            }
        }
    }
}
