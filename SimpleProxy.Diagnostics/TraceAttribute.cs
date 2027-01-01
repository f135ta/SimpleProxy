namespace SimpleProxy.Diagnostics
{
    using System;
    using Attributes;

    /// <summary>
    /// Creates an optional distributed tracing activity around the intercepted operation
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Event)]
    public sealed class TraceAttribute : MethodInterceptionAttribute
    {
    }
}
