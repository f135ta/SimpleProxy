namespace SimpleProxy.MemoryProbe
{
    using System.Runtime.CompilerServices;

    /// <summary>
    /// Supplies the same non-disposable target for each measured transient proxy
    /// </summary>
    public sealed class ProbeService : IProbeService
    {
        /// <inheritdoc/>
        [Probe]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Read(int value) => value + 1;
    }
}
