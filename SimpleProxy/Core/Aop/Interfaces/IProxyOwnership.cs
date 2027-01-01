namespace SimpleProxy.Core.Aop.Interfaces
{
    using System;

    /// <summary>
    /// Coordinates target disposal when both a container and its proxy retain the same ownership handle
    /// </summary>
    public interface IProxyOwnership : IDisposable, IAsyncDisposable
    {
        /// <summary>
        /// Gets whether synchronous disposal can release the owned target without blocking
        /// </summary>
        bool CanDisposeSynchronously => true;

    }
}
