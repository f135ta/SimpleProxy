namespace SimpleProxy.Tests.Ownership
{
    using System;

    /// <summary>
    /// Exposes target identity for generated DI ownership checks
    /// </summary>
    internal interface IOwnershipContract
    {
        /// <summary>
        /// Gets the created target identity
        /// </summary>
        /// <returns>Unique target identifier</returns>
        Guid GetId();
    }
}
