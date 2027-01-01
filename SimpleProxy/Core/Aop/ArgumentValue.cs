namespace SimpleProxy.Core.Aop
{
    using System.Runtime.CompilerServices;

    /// <summary>
    /// Preserves ordinary cast semantics while avoiding boxing when generated and requested types match
    /// </summary>
    public static class ArgumentValue
    {
        /// <summary>
        /// Converts a generated value to the requested argument type
        /// </summary>
        /// <typeparam name="TFrom">Generated storage type</typeparam>
        /// <typeparam name="TTo">Requested access type</typeparam>
        /// <param name="value">Value being converted</param>
        /// <returns>Value represented as the requested type</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TTo Cast<TFrom, TTo>(TFrom value)
        {
            if (typeof(TFrom) == typeof(TTo))
            {
                return Unsafe.As<TFrom, TTo>(ref value);
            }

            return (TTo)(object)value!;
        }
    }
}
