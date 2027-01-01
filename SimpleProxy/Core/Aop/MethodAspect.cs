namespace SimpleProxy.Core.Aop
{
    using Interfaces;

    /// <summary>
    /// Supplies optional hooks so an aspect only overrides the behavior it needs
    /// </summary>
    public abstract class MethodAspect : IMethodAspect
    {
        /// <summary>
        /// Validates operation compatibility once while its generated proxy is constructed
        /// </summary>
        /// <param name="site">Cached contract and target metadata</param>
        public virtual void Validate(MethodSite site)
        {
        }

        /// <summary>
        /// Selects awaited dispatch once during binding so optional asynchronous features keep synchronous fast paths
        /// </summary>
        /// <param name="site">Operation whose hooks are being bound</param>
        /// <returns>Whether this aspect needs awaited hooks for this operation</returns>
        public virtual bool UsesAsynchronousHooks(MethodSite site) => this is IAsyncMethodAspect;

        /// <inheritdoc/>
        public virtual void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
        }

        /// <inheritdoc/>
        public virtual void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
        }

        /// <inheritdoc/>
        public virtual void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
        }

        /// <inheritdoc/>
        public virtual void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
        }
    }
}
