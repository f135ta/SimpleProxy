namespace SimpleProxy.Tests.Caching
{
    using System.Threading.Tasks;
    using SimpleProxy.Caching;

    /// <summary>
    /// Exercises cached target results with independently applied result transformations
    /// </summary>
    internal interface ICacheCompositionContract
    {
        /// <summary>
        /// Returns a synchronous target result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented value</returns>
        [Cache]
        int Read(int value);

        /// <summary>
        /// Returns a completed task result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented value</returns>
        [Cache]
        Task<int> ReadAsync(int value);

        /// <summary>
        /// Returns an inline value-task result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented value</returns>
        [Cache]
        ValueTask<int> ReadValueAsync(int value);

        /// <summary>
        /// Returns a suspended task result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented value after release</returns>
        [Cache]
        Task<int> WaitAsync(int value);

        /// <summary>
        /// Returns a suspended value-task result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented value after release</returns>
        [Cache]
        ValueTask<int> WaitValueAsync(int value);
    }
}
