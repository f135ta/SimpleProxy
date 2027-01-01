namespace SimpleProxy.Tests.DependencyInjection
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Provides public operations for runtime interface proxy tests
    /// </summary>
    public interface ITrackedService
    {
        /// <summary>
        /// Gets the target dependency through an interface-only attribute
        /// </summary>
        /// <returns>Dependency supplied to the target constructor</returns>
        [Track("interface")]
        ScopeMarker GetMarker();

        /// <summary>
        /// Gets the target identity
        /// </summary>
        /// <returns>Identifier unique to the target instance</returns>
        Guid GetId();

        /// <summary>
        /// Exercises implementation attribute precedence
        /// </summary>
        [Track("interface")]
        void ImplementationWins();

        /// <summary>
        /// Gets a value after an asynchronous continuation
        /// </summary>
        /// <returns>Task producing the test value</returns>
        [Track("interface")]
        Task<int> GetValueAsync();
    }
}
