namespace SimpleProxy.MemoryProbe
{
#if BASELINE
    using Interfaces;

    /// <summary>
    /// Observes the baseline lifecycle without changing arguments or results
    /// </summary>
    public sealed class ProbeAspect : IMethodInterceptor
    {
        /// <inheritdoc/>
        public void BeforeInvoke(InvocationContext invocationContext)
        {
        }

        /// <inheritdoc/>
        public void AfterInvoke(InvocationContext invocationContext, object methodResult)
        {
        }
    }
#else
    using Core.Aop;

    /// <summary>
    /// Observes the generated lifecycle without changing arguments or results
    /// </summary>
    public sealed class ProbeAspect : MethodAspect
    {
    }
#endif
}
