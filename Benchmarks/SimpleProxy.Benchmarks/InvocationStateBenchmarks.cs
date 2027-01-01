#nullable enable
namespace SimpleProxy.Benchmarks
{
    using System;
    using BenchmarkDotNet.Attributes;
    using Core.Aop;
    using Core.Aop.Interfaces;

    /// <summary>
    /// Compares fresh-call scalar and managed state storage using equivalent values
    /// </summary>
    [MemoryDiagnoser]
    public class InvocationStateBenchmarks
    {
        private static readonly InvocationStateKey<long> ScalarKey = new InvocationStateKey<long>();
        private static readonly InvocationStateKey<(string, long)> ManagedKey = new InvocationStateKey<(string, long)>();

        /// <summary>
        /// Allocates legacy string-keyed storage and a boxed timestamp
        /// </summary>
        /// <returns>Stored timestamp</returns>
        [Benchmark(Baseline = true)]
        public long LegacyScalar()
        {
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetTemporaryData("timestamp", 17L);
            return (long)context.GetTemporaryData("timestamp")!;
        }

        /// <summary>
        /// Stores a timestamp inline without a dictionary or boxing
        /// </summary>
        /// <returns>Stored timestamp</returns>
        [Benchmark]
        public long TypedScalar()
        {
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetState(ScalarKey, 17L);
            context.TryGetState(ScalarKey, out var value);
            return value;
        }

        /// <summary>
        /// Boxes a managed struct in legacy dictionary storage
        /// </summary>
        /// <returns>Stored number</returns>
        [Benchmark]
        public long LegacyManaged()
        {
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetTemporaryData("managed", ("value", 17L));
            return ((ValueTuple<string, long>)context.GetTemporaryData("managed")!).Item2;
        }

        /// <summary>
        /// Uses one typed holder for managed state without a dictionary or boxed struct
        /// </summary>
        /// <returns>Stored number</returns>
        [Benchmark]
        public long TypedManaged()
        {
            var context = default(InvocationContext<EmptyArguments, int>);
            context.SetState(ManagedKey, ("value", 17L));
            context.TryGetState(ManagedKey, out var value);
            return value.Item2;
        }

        /// <summary>
        /// Supplies no operation arguments to state-only measurements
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
