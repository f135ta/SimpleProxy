namespace SimpleProxy.Benchmarks
{
    using Interfaces;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Supplies minimal operations so proxy costs remain visible in measurements
    /// </summary>
    public sealed class BenchmarkService : IBenchmarkService
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Plain(int value) => value + 1;

        /// <inheritdoc/>
        [Measure]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Decorated(int value) => value + 1;

        /// <inheritdoc/>
        [Measure]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public Task<int> CompletedAsync(int value) => Task.FromResult(value + 1);

        /// <inheritdoc/>
        [Measure]
        public async Task<int> YieldingAsync(int value)
        {
            await Task.Yield();
            return value + 1;
        }
    }
}
