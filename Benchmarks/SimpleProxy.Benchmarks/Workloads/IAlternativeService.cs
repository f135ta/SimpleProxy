namespace SimpleProxy.Benchmarks.Workloads
{
    using System.Threading.Tasks;
    using Core.Generation;

    /// <summary>
    /// Defines equivalent workloads for the generated proxy benchmarks
    /// </summary>
    [GenerateProxy("GeneratedServiceProxy")]
    public interface IAlternativeService
    {
        /// <summary>
        /// Increments a synchronous value
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Incremented value</returns>
        int Add(int value);

        /// <summary>
        /// Returns a completed task result
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Completed task containing the result</returns>
        Task<int> CompletedAsync(int value);

        /// <summary>
        /// Returns an inline value-task result
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Inline value-task result</returns>
        ValueTask<int> CompletedValueAsync(int value);

        /// <summary>
        /// Completes a task after scheduling a continuation
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Task containing the result after suspension</returns>
        Task<int> YieldingAsync(int value);

        /// <summary>
        /// Completes a value task after scheduling a continuation
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Value task containing the result after suspension</returns>
        ValueTask<int> YieldingValueAsync(int value);
    }
}
