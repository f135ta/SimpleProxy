namespace PackageConsumer
{
    using System.Threading.Tasks;

    /// <summary>
    /// Supplies ordinary target operations without interception machinery
    /// </summary>
    internal sealed class Worker : IWorker
    {
        /// <summary>
        /// Gets the number of synchronous target calls before caching
        /// </summary>
        public static int SyncCalls { get; private set; }

        /// <inheritdoc/>
        public int Run(int? value)
        {
            SyncCalls++;
            return value.GetValueOrDefault();
        }

        /// <inheritdoc/>
        public Task<int> RunAsync(string text) => Task.FromResult(text.Length);

        /// <inheritdoc/>
        public int CheckContext(ProbeDbContext? context = null) => context != null ? 1 : 0;
    }
}
