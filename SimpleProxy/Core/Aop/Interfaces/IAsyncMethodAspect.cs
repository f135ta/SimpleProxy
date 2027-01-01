namespace SimpleProxy.Core.Aop.Interfaces
{
    using System.Threading.Tasks;

    /// <summary>
    /// Defines awaited hooks that retain updated call state without async-void callbacks
    /// </summary>
    public interface IAsyncMethodAspect : IMethodAspect
    {
        /// <summary>
        /// Gets whether synchronous operations must reject this aspect instead of using its synchronous hooks
        /// </summary>
        bool RequiresAsynchronousOperation => true;

        /// <summary>
        /// Awaits before-target work and retains its updated invocation state
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">State belonging only to this invocation</param>
        /// <returns>Completion after the hook finishes</returns>
        ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Awaits after-target work and retains its updated invocation state
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">State belonging only to this invocation</param>
        /// <returns>Completion after the hook finishes</returns>
        ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Awaits failure handling and retains its updated invocation state
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">State containing the failure</param>
        /// <returns>Completion after the hook finishes</returns>
        ValueTask OnExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;

        /// <summary>
        /// Awaits per-call cleanup on every entered path
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">State belonging only to this invocation</param>
        /// <returns>Completion after cleanup finishes</returns>
        ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments;
    }
}
