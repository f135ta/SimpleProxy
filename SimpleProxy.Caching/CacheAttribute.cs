namespace SimpleProxy.Caching
{
    using Attributes;
    using System;

    /// <summary>
    /// Caches successful target results before completion hooks within one proxy and operation
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class CacheAttribute : MethodInterceptionAttribute
    {
        /// <summary>
        /// Gets or sets absolute entry lifetime in milliseconds or zero for no time-based expiry
        /// </summary>
        public int MillisecondsToExpire { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of argument combinations retained for one operation
        /// </summary>
        public int MaximumEntries { get; set; } = 256;

        /// <summary>
        /// Gets or sets whether concurrent Task or ValueTask result misses share one target execution
        /// </summary>
        public bool CoalesceMisses { get; set; }

    }
}
