namespace SimpleProxy.Core.Aop.Interfaces
{
    /// <summary>
    /// Allows generated typed target calls without delegates, closures or reflected dispatch
    /// </summary>
    /// <typeparam name="TTarget">Target contract stored by the generated proxy</typeparam>
    /// <typeparam name="TArguments">Generated argument storage</typeparam>
    /// <typeparam name="TReturn">Actual target return type</typeparam>
    public interface ITargetInvoker<TTarget, TArguments, TReturn> where TArguments : struct, IInvocationArguments
    {
        /// <summary>
        /// Invokes the target using the current typed argument values
        /// </summary>
        /// <param name="target">Target receiving the generated call</param>
        /// <param name="arguments">Typed arguments after before hooks have completed</param>
        /// <returns>Target result or awaitable</returns>
        static abstract TReturn Invoke(TTarget target, ref TArguments arguments);
    }
}
