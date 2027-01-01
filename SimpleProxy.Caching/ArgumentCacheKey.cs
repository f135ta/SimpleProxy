#nullable enable
namespace SimpleProxy.Caching
{
    using System;
    using Core.Aop;
    using Core.Aop.Interfaces;

    /// <summary>
    /// Snapshots supported immutable arguments with exact equality instead of method-name or hash-only keys
    /// </summary>
    internal sealed class ArgumentCacheKey : IEquatable<ArgumentCacheKey>
    {
        private static readonly ArgumentCacheKey Empty = new ArgumentCacheKey(Array.Empty<object?>());
        private readonly object?[] Values;
        private readonly int Hash;

        /// <summary>
        /// Initializes an immutable argument snapshot
        /// </summary>
        /// <param name="values">Owned argument values</param>
        private ArgumentCacheKey(object?[] values)
        {
            this.Values = values;
            var hash = new HashCode();
            foreach (var value in values)
            {
                AddScalarHash(ref hash, value);
            }

            this.Hash = hash.ToHashCode();
        }

        /// <summary>
        /// Captures closed immutable arguments without retaining cancellation control state
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result type</typeparam>
        /// <param name="invocation">Current invocation</param>
        /// <returns>Stable argument snapshot</returns>
        internal static ArgumentCacheKey Create<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            var count = invocation.Site.Parameters.Count;

            if (count == 0 || (count == 1 && invocation.Site.CancellationTokenIndex == 0))
            {
                return Empty;
            }

            var values = new object?[count];
            for (var index = 0; index < values.Length; index++)
            {
                if (index == invocation.Site.CancellationTokenIndex)
                {
                    continue;
                }

                if (!IsSupported(invocation.GetParameterType(index)))
                {
                    throw new InvalidOperationException("Cache arguments must use immutable scalar types; use a custom aspect with an explicit snapshot policy for complex or mutable arguments");
                }

                values[index] = invocation.GetParameterValue<object?>(index);
            }

            return new ArgumentCacheKey(values);
        }

        /// <summary>
        /// Identifies types whose equality cannot change after a key has been captured
        /// </summary>
        /// <param name="type">Declared argument type</param>
        /// <returns>Whether the built-in cache can snapshot the value safely</returns>
        internal static bool IsSupported(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type.IsEnum || type == typeof(string) || type == typeof(bool) || type == typeof(char)
                || type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
                || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong)
                || type == typeof(float) || type == typeof(double) || type == typeof(decimal)
                || type == typeof(Guid) || type == typeof(DateTime) || type == typeof(DateTimeOffset)
                || type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(TimeSpan);
        }

        /// <inheritdoc/>
        public bool Equals(ArgumentCacheKey? other)
        {
            if (other == null || this.Hash != other.Hash || this.Values.Length != other.Values.Length)
            {
                return false;
            }

            // Keep indexed dispatch and early exits explicit in allocation-sensitive argument and metadata paths
            // ReSharper disable once LoopCanBeConvertedToQuery
            for (var index = 0; index < this.Values.Length; index++)
            {
                if (!ScalarEquals(this.Values[index], other.Values[index]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ArgumentCacheKey other && this.Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => this.Hash;

        /// <summary>
        /// Includes observable scalar representation details that ordinary value equality ignores
        /// </summary>
        /// <param name="hash">Current argument hash</param>
        /// <param name="value">Captured scalar value</param>
        private static void AddScalarHash(ref HashCode hash, object? value)
        {
            switch (value)
            {
                case DateTime dateTime:
                    hash.Add(dateTime.ToBinary());
                    break;
                case DateTimeOffset offset:
                    hash.Add(offset.Ticks);
                    hash.Add(offset.Offset.Ticks);
                    break;
                case double number:
                    hash.Add(BitConverter.DoubleToInt64Bits(number));
                    break;
                case float number:
                    hash.Add(BitConverter.SingleToInt32Bits(number));
                    break;
                case decimal number:
                    Span<int> bits = stackalloc int[4];
                    decimal.GetBits(number, bits);
                    // Keep indexed dispatch and early exits explicit in allocation-sensitive argument and metadata paths
                    // ReSharper disable once ForCanBeConvertedToForeach
                    for (var index = 0; index < bits.Length; index++)
                    {
                        hash.Add(bits[index]);
                    }

                    break;
                default:
                    hash.Add(value);
                    break;
            }
        }

        /// <summary>
        /// Compares snapshots without collapsing signed zero, decimal scale, date kind or time-zone offset
        /// </summary>
        /// <param name="left">First captured value</param>
        /// <param name="right">Second captured value</param>
        /// <returns>Whether the observable representations match</returns>
        private static bool ScalarEquals(object? left, object? right)
        {
            if (left is DateTime leftDate && right is DateTime rightDate)
            {
                return leftDate.ToBinary() == rightDate.ToBinary();
            }

            if (left is DateTimeOffset leftOffset && right is DateTimeOffset rightOffset)
            {
                return leftOffset.Ticks == rightOffset.Ticks && leftOffset.Offset == rightOffset.Offset;
            }

            if (left is double leftDouble && right is double rightDouble)
            {
                return BitConverter.DoubleToInt64Bits(leftDouble) == BitConverter.DoubleToInt64Bits(rightDouble);
            }

            if (left is float leftFloat && right is float rightFloat)
            {
                return BitConverter.SingleToInt32Bits(leftFloat) == BitConverter.SingleToInt32Bits(rightFloat);
            }

            if (left is decimal leftDecimal && right is decimal rightDecimal)
            {
                Span<int> leftBits = stackalloc int[4];
                Span<int> rightBits = stackalloc int[4];
                decimal.GetBits(leftDecimal, leftBits);
                decimal.GetBits(rightDecimal, rightBits);
                return leftBits.SequenceEqual(rightBits);
            }

            return Equals(left, right);
        }
    }
}
