namespace SimpleProxy.Core.Aop.Interfaces
{
    /// <summary>
    /// Scopes ambient state around the actual target call without leaking it into the caller
    /// </summary>
    public interface ITargetInvocationObserver
    {
        /// <summary>
        /// Activates target-only ambient state immediately before invoking the service
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <param name="invocation">Current call state</param>
        void TargetStarting<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Restores caller ambient state after the target returns its value or awaitable, including on failure
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <param name="invocation">Current call state</param>
        void TargetReturned<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;
    }
}
