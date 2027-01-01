#nullable enable
namespace SimpleProxy.Tests.Aop
{
    using System;
    using Core.Aop;
    using Core.Aop.Interfaces;
    using NUnit.Framework;

    /// <summary>
    /// Verifies typed inline values, overflow promotion and compatibility with legacy per-call data
    /// </summary>
    public sealed class InvocationStateTests
    {
        /// <summary>
        /// Keeps repeated small scalar writes and reads free of managed allocations
        /// </summary>
        [Test]
        public void Given_ScalarState_When_UpdatedAndRead_Should_AllocateNothing()
        {
            var key = new InvocationStateKey<long>();
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetState(key, 1L);
            for (var index = 0; index < 10000; index++)
            {
                context.SetState(key, index);
                context.TryGetState(key, out _);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < 10000; index++)
            {
                context.SetState(key, index);
                context.TryGetState(key, out _);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(context.TryGetState(key, out var value), Is.True);
            Assert.That(value, Is.EqualTo(9999));
        }

        /// <summary>
        /// Preserves default values and distinct keys when typed and string storage are combined
        /// </summary>
        [Test]
        public void Given_MixedState_When_StorageSpills_Should_RetainEachTypedValue()
        {
            var first = new InvocationStateKey<long>();
            var second = new InvocationStateKey<long>();
            var reference = new InvocationStateKey<string?>();
            var composite = new InvocationStateKey<(string Text, long Number)>();
            var context = default(InvocationContext<EmptyArguments, int>);
            Assert.That(context.TryGetState(first, out _), Is.False);
            context.SetState(first, long.MinValue);
            context.SetTemporaryData("legacy", 17);
            context.SetState(second, 0L);
            context.SetState(reference, null);
            context.SetState(composite, ("typed", long.MaxValue));
            context.SetState(first, 23L);
            Assert.That(context.TryGetState(first, out var firstValue), Is.True);
            Assert.That(firstValue, Is.EqualTo(23));
            Assert.That(context.TryGetState(second, out var secondValue), Is.True);
            Assert.That(secondValue, Is.Zero);
            Assert.That(context.TryGetState(reference, out var text), Is.True);
            Assert.That(text, Is.Null);
            Assert.That(context.TryGetState(composite, out var pair), Is.True);
            Assert.That(pair, Is.EqualTo(("typed", long.MaxValue)));
            Assert.That(context.GetTemporaryData("legacy"), Is.EqualTo(17));
        }

        /// <summary>
        /// Keeps a managed typed holder readable after dictionary promotion and repeated replacement
        /// </summary>
        [Test]
        public void Given_ManagedState_When_Promoted_Should_PreserveReferences()
        {
            var key = new InvocationStateKey<object>();
            var first = new object();
            var second = new object();
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetState(key, first);
            Assert.That(context.TryGetState(key, out var initial), Is.True);
            Assert.That(initial, Is.SameAs(first));
            context.SetTemporaryData("other", true);
            context.SetState(key, second);
            Assert.That(context.TryGetState(key, out var replacement), Is.True);
            Assert.That(replacement, Is.SameAs(second));
        }

        /// <summary>
        /// Supplies empty generated argument storage for state-only tests
        /// </summary>
        private readonly struct EmptyArguments : IInvocationArguments
        {
            /// <inheritdoc/>
            public int Count => 0;

            /// <inheritdoc/>
            public bool IsNull(int index) => throw new ArgumentOutOfRangeException(nameof(index));

            /// <inheritdoc/>
            public T Get<T>(int index) => throw new ArgumentOutOfRangeException(nameof(index));

            /// <inheritdoc/>
            public void Set<T>(int index, T value) => throw new ArgumentOutOfRangeException(nameof(index));

            /// <inheritdoc/>
            public Type GetArgumentType(int index) => throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
