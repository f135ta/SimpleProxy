namespace SimpleProxy.MemoryProbe
{
    /// <summary>
    /// Keeps one identical intercepted operation across both runtime implementations
    /// </summary>
    public interface IProbeService
    {
        /// <summary>
        /// Increments a supplied value without target allocations
        /// </summary>
        /// <param name="value">Value to increment</param>
        /// <returns>Incremented value</returns>
        int Read(int value);
    }
}
