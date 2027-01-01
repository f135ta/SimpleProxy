#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Coordinates disposal of a created target shared by its container and generated proxy
    /// </summary>
    /// <typeparam name="TContract">Target interface contract</typeparam>
    internal sealed class TargetOwnership<TContract> : IProxyOwnership where TContract : class
    {
        private int Disposed;

        /// <summary>
        /// Initializes ownership after the target constructor completes
        /// </summary>
        /// <param name="target">Created target owned by this handle</param>
        internal TargetOwnership(TContract target)
        {
            ArgumentNullException.ThrowIfNull(target);
            this.Target = target;
        }

        /// <summary>
        /// Gets the target shared with its generated proxy
        /// </summary>
        internal TContract Target { get; }

        /// <inheritdoc/>
        public bool CanDisposeSynchronously => this.Target is not IAsyncDisposable || this.Target is IDisposable;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Volatile.Read(ref this.Disposed) != 0)
            {
                return;
            }

            if (!this.CanDisposeSynchronously)
            {
                throw new InvalidOperationException("This proxy owns an asynchronous-only target; use DisposeAsync on the proxy and its service scope");
            }

            if (Interlocked.Exchange(ref this.Disposed, 1) == 0 && this.Target is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref this.Disposed, 1) != 0)
            {
                return ValueTask.CompletedTask;
            }

            if (this.Target is IAsyncDisposable asynchronous)
            {
                return asynchronous.DisposeAsync();
            }

            (this.Target as IDisposable)?.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
