namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System.Threading.Tasks;

    /// <summary>
    /// Supplies optional awaited hooks while retaining synchronous hook defaults
    /// </summary>
    public abstract class AsyncMethodAspect : MethodAspect, IAsyncMethodAspect
    {
        /// <inheritdoc/>
        public virtual bool RequiresAsynchronousOperation => true;

        /// <inheritdoc/>
        public virtual ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            this.Before(ref invocation.Value);
            return ValueTask.CompletedTask;
        }

        /// <inheritdoc/>
        public virtual ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            this.After(ref invocation.Value);
            return ValueTask.CompletedTask;
        }

        /// <inheritdoc/>
        public virtual ValueTask OnExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            this.OnException(ref invocation.Value);
            return ValueTask.CompletedTask;
        }

        /// <inheritdoc/>
        public virtual ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            this.Finally(ref invocation.Value);
            return ValueTask.CompletedTask;
        }
    }
}
