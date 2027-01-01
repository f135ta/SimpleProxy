namespace SimpleProxy.Benchmarks.Workloads
{
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Provides identical target operations to every proxy benchmark
    /// </summary>
    public sealed class AlternativeService : IAlternativeService
    {
        /// <inheritdoc/>
        [Measure]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Add(int value) => value + 1;

        /// <inheritdoc/>
        [Measure]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public Task<int> CompletedAsync(int value) => Task.FromResult(value + 1);

        /// <inheritdoc/>
        [Measure]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public ValueTask<int> CompletedValueAsync(int value) => new ValueTask<int>(value + 1);

        /// <inheritdoc/>
        [Measure]
        public async Task<int> YieldingAsync(int value)
        {
            await Task.Yield();
            return value + 1;
        }

        /// <inheritdoc/>
        [Measure]
        public async ValueTask<int> YieldingValueAsync(int value)
        {
            await Task.Yield();
            return value + 1;
        }
    }
}
