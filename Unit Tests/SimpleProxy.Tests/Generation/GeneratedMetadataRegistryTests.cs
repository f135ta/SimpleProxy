namespace SimpleProxy.Tests.Generation
{
    using System.Threading.Tasks;
    using Core.Generation;
    using NUnit.Framework;

    /// <summary>
    /// Verifies independent generated assemblies can contribute metadata without replacing the first factory
    /// </summary>
    public sealed class GeneratedMetadataRegistryTests
    {
        /// <summary>
        /// Publishes concurrent mappings and retains both target implementations
        /// </summary>
        [Test]
        public void Given_IndependentRegistrations_When_PublishedConcurrently_Should_RetainBothMappings()
        {
            var contract = typeof(IContract).GetMethod(nameof(IContract.Read))!;
            var first = typeof(FirstTarget).GetMethod(nameof(FirstTarget.Read))!;
            var second = typeof(SecondTarget).GetMethod(nameof(SecondTarget.Read))!;
            Parallel.Invoke(
                () => GeneratedProxyRegistry<IContract>.Register(static (target, _, _, _, _) => target, (_, target) => target == typeof(FirstTarget) ? first : null),
                () => GeneratedProxyRegistry<IContract>.Register(static (target, _, _, _, _) => target, (_, target) => target == typeof(SecondTarget) ? second : null));
            Assert.That(GeneratedProxyRegistry<IContract>.FindImplementation(contract, typeof(FirstTarget)), Is.EqualTo(first));
            Assert.That(GeneratedProxyRegistry<IContract>.FindImplementation(contract, typeof(SecondTarget)), Is.EqualTo(second));
            Assert.That(GeneratedProxyRegistry<IContract>.FindImplementation(contract, typeof(object)), Is.Null);
        }

        /// <summary>
        /// Isolates registration state from application proxy roots
        /// </summary>
        private interface IContract
        {
            /// <summary>
            /// Reads a target value
            /// </summary>
            /// <returns>Target identity</returns>
            int Read();
        }

        /// <summary>
        /// Supplies one independent implementation mapping
        /// </summary>
        private sealed class FirstTarget : IContract
        {
            /// <inheritdoc/>
            public int Read() => 1;
        }

        /// <summary>
        /// Supplies another independent implementation mapping
        /// </summary>
        private sealed class SecondTarget : IContract
        {
            /// <inheritdoc/>
            public int Read() => 2;
        }
    }
}
