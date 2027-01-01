namespace SimpleProxy.Core.Contracts
{
    using System;

    /// <summary>
    /// Requires a non-null string containing at least one character
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class NotEmptyAttribute : Attribute
    {
    }
}
