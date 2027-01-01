namespace SimpleProxy.Core.Aop.Interfaces
{
    /// <summary>
    /// Defines synchronous AOP hooks over isolated typed invocation state
    /// </summary>
    public interface IMethodAspect
    {
        /// <summary>
        /// Inspects or changes arguments and optionally bypasses the target
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Mutable state belonging only to this invocation</param>
        // The interface defines the lifecycle contract available to consumer aspects
        // ReSharper disable once UnusedMemberInSuper.Global
        void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Inspects or changes the successful operation result
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Mutable state belonging only to this invocation</param>
        // The interface defines the lifecycle contract available to consumer aspects
        // ReSharper disable once UnusedMemberInSuper.Global
        void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Observes, translates or handles an operation failure
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Mutable state containing the failure</param>
        // The interface defines the lifecycle contract available to consumer aspects
        // ReSharper disable once UnusedMemberInSuper.Global
        void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Releases per-call state on successful, bypassed and failed paths
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Mutable state belonging only to this invocation</param>
        // The interface defines the lifecycle contract available to consumer aspects
        // ReSharper disable once UnusedMemberInSuper.Global
        void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;
    }
}
