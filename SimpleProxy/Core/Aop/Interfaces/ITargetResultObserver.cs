namespace SimpleProxy.Core.Aop.Interfaces
{
    /// <summary>
    /// Observes successful logical target results before ordinary completion hooks transform them
    /// </summary>
    public interface ITargetResultObserver
    {
        /// <summary>
        /// Observes an actual target completion without running on bypass or recovered failures
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical target result</typeparam>
        /// <param name="invocation">Read-only state containing the untransformed target result</param>
        void TargetCompleted<TArguments, TResult>(in InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Observes the primary failure before each caller's exception hooks translate or recover it
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical target result</typeparam>
        /// <param name="invocation">Read-only state containing the primary failure</param>
        void InvocationFailed<TArguments, TResult>(in InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
        }
    }
}
