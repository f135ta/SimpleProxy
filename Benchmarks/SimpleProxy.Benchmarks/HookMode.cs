namespace SimpleProxy.Benchmarks
{
    /// <summary>
    /// Selects synchronous, synchronously completed or genuinely suspended aspect hooks
    /// </summary>
    public enum HookMode
    {
        Synchronous,
        Completed,
        Suspended
    }
}
