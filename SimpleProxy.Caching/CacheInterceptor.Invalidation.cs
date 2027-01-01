namespace SimpleProxy.Caching
{
    using System;
    using System.Reflection;

    /// <summary>
    /// Detaches invalidated stores so pre-existing work cannot refill a proxy's new cache
    /// </summary>
    public sealed partial class CacheInterceptor
    {
        /// <summary>
        /// Invalidates all cached operations on this exact proxy instance
        /// </summary>
        /// <param name="proxy">Generated proxy whose cache should be invalidated</param>
        public static void Invalidate(object proxy)
        {
            ArgumentNullException.ThrowIfNull(proxy);
            Caches.Remove(proxy);
        }

        /// <summary>
        /// Invalidates one exact closed contract method on this proxy instance
        /// </summary>
        /// <param name="proxy">Generated proxy whose operation should be invalidated</param>
        /// <param name="operation">Contract method, closed when generic</param>
        public static void Invalidate(object proxy, MethodInfo operation)
        {
            ArgumentNullException.ThrowIfNull(proxy);
            ArgumentNullException.ThrowIfNull(operation);

            if (Caches.TryGetValue(proxy, out var operations) && operations != null)
            {
                operations.TryRemove(operation, out _);
            }
        }
    }
}
