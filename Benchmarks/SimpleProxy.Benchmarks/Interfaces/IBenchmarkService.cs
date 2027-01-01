namespace SimpleProxy.Benchmarks.Interfaces
{
    using System.Threading.Tasks;

    /// <summary>
    /// Exposes equivalent plain and intercepted operations for proxy measurements
    /// </summary>
    public interface IBenchmarkService
    {
        /// <summary>
        /// Returns a synchronous value without an interception attribute
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Incremented value</returns>
        int Plain(int value);

        /// <summary>
        /// Returns a synchronous value with interception enabled
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Incremented value</returns>
        int Decorated(int value);

        /// <summary>
        /// Returns an already completed asynchronous result
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Task containing the incremented value</returns>
        Task<int> CompletedAsync(int value);

        /// <summary>
        /// Returns an asynchronous result after a continuation
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Task containing the incremented value</returns>
        Task<int> YieldingAsync(int value);
    }
}
