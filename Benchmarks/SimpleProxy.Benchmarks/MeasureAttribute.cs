namespace SimpleProxy.Benchmarks
{
    using Attributes;

    /// <summary>
    /// Selects the minimal interceptor used by the benchmark workload
    /// </summary>
    public sealed class MeasureAttribute : MethodInterceptionAttribute
    {
    }
}
