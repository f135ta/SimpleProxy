namespace SimpleProxy.Benchmarks
{
    using Core.Aop;

    /// <summary>
    /// Measures registered typed aspect dispatch without adding application work
    /// </summary>
    public sealed class MeasureInterceptor : MethodAspect
    {
    }
}
