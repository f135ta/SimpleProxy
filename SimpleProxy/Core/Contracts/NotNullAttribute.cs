namespace SimpleProxy.Core.Contracts
{
    using System;

    /// <summary>
    /// Requires a non-null argument before the proxied operation executes
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class NotNullAttribute : Attribute
    {
    }
}
