namespace SimpleProxy.Benchmarks.Workloads
{
    using System.Runtime.CompilerServices;

    /// <summary>
    /// Keeps application benchmark target work small and non-inlined
    /// </summary>
    public sealed class ApplicationService : IApplicationService
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Read(int value) => value;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Cached() => 42;
    }
}
