#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Runtime.CompilerServices;

    /// <summary>
    /// Identifies one typed invocation value without string keys or value boxing
    /// </summary>
    /// <typeparam name="T">State value stored by the owning aspect</typeparam>
    public sealed class InvocationStateKey<T> : IInvocationStateKey
    {
        internal static readonly bool CanInline = !RuntimeHelpers.IsReferenceOrContainsReferences<T>() && Unsafe.SizeOf<T>() <= sizeof(long);

        /// <summary>
        /// Creates an independent key intended to be reused across calls
        /// </summary>
        public InvocationStateKey()
        {
        }

        /// <inheritdoc/>
        object IInvocationStateKey.Materialize(long bits)
        {
            if (!CanInline)
            {
                throw new InvalidOperationException("Only small reference-free state can be materialized from inline storage");
            }

            return new InvocationTypedState<T>(this, Unsafe.As<long, T>(ref bits));
        }
    }
}
