#nullable enable
namespace SimpleProxy.Core.Generation
{
    using System;
    using System.Reflection;
    using System.Threading;

    /// <summary>
    /// Combines implementation metadata emitted by independently generated consumer assemblies
    /// </summary>
    /// <typeparam name="TContract">Closed interface contract</typeparam>
    public static partial class GeneratedProxyRegistry<TContract>
    {
        // Each closed contract owns its generated implementation mappings
        // ReSharper disable once StaticMemberInGenericType
        private static Func<MethodInfo, Type, MethodInfo?>[] MetadataResolvers = Array.Empty<Func<MethodInfo, Type, MethodInfo?>>();

        /// <summary>
        /// Resolves metadata across generated libraries and applications regardless of factory registration order
        /// </summary>
        /// <param name="method">Generated contract method definition</param>
        /// <param name="targetType">Actual target implementation type</param>
        /// <returns>Compiler-selected implementation or null when no assembly supplied a mapping</returns>
        public static MethodInfo? FindImplementation(MethodInfo method, Type targetType)
        {
            foreach (var resolver in Volatile.Read(ref MetadataResolvers))
            {
                var implementation = resolver(method, targetType);

                if (implementation != null)
                {
                    return implementation;
                }
            }

            return null;
        }

        /// <summary>
        /// Publishes one immutable resolver snapshot without retaining additional state on proxy instances
        /// </summary>
        /// <param name="resolver">Generated assembly implementation mappings</param>
        private static void RegisterMetadataResolver(Func<MethodInfo, Type, MethodInfo?> resolver)
        {
            while (true)
            {
                var snapshot = Volatile.Read(ref MetadataResolvers);

                if (Array.IndexOf(snapshot, resolver) >= 0)
                {
                    return;
                }

                var updated = new Func<MethodInfo, Type, MethodInfo?>[snapshot.Length + 1];
                Array.Copy(snapshot, updated, snapshot.Length);
                updated[snapshot.Length] = resolver;

                if (ReferenceEquals(Interlocked.CompareExchange(ref MetadataResolvers, updated, snapshot), snapshot))
                {
                    return;
                }
            }
        }
    }
}
