#nullable enable

namespace SimpleProxy.Tests.Contracts
{
    using System;
    using System.Threading.Tasks;
    using SimpleProxy.Caching;
    using Core.Contracts;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies built-in parameter contracts through generated typed checks
    /// </summary>
    public sealed class GeneratedParameterContractTests
    {
        /// <summary>
        /// Verifies null and empty values fail before the target runs with the original parameter name
        /// </summary>
        [Test]
        public void Given_InvalidInputs_When_Called_Should_RejectBeforeTargetExecution()
        {
            using (var fixture = new Fixture())
            {
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.That(Assert.Throws<ArgumentNullException>(() => fixture.Proxy.Read(null))!.ParamName, Is.EqualTo("value"));
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentNullException>(() => fixture.Proxy.ReadNonempty(null));
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentException>(() => fixture.Proxy.ReadNonempty(string.Empty));
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentNullException>(() => fixture.Proxy.ReadNullable(null));
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentNullException>(() => fixture.Proxy.Generic<string>(null));
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentException>(() => fixture.Proxy.Implementation(string.Empty));
                Assert.That(fixture.State.Calls, Is.Zero);
            }
        }

        /// <summary>
        /// Verifies valid values and whitespace semantics remain explicit
        /// </summary>
        [Test]
        public void Given_ValidInputs_When_Called_Should_PreserveTypedValues()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Read("text"), Is.EqualTo(4));
                Assert.That(fixture.Proxy.ReadNonempty(" "), Is.EqualTo(1));
                Assert.That(fixture.Proxy.ReadNullable(7), Is.EqualTo(7));
                Assert.That(fixture.Proxy.Generic(42), Is.EqualTo(42));
                Assert.That(fixture.Proxy.Generic("text"), Is.EqualTo("text"));
                Assert.That(fixture.State.Calls, Is.EqualTo(5));
            }
        }

        /// <summary>
        /// Verifies accessor parameter annotations are enforced before property mutation
        /// </summary>
        [Test]
        public void Given_SetterContract_When_InvalidValueAssigned_Should_PreservePreviousPropertyValue()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Name = "valid";
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentException>(() => fixture.Proxy.Name = string.Empty);
                Assert.That(fixture.Proxy.Name, Is.EqualTo("valid"));
                Assert.That(fixture.State.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies cached methods still enforce input contracts before returning results
        /// </summary>
        [Test]
        public void Given_CachedOperation_When_InvalidKeyProvided_Should_EnforceContract()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Cached("valid");
                fixture.Proxy.Cached("valid");
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ArgumentException>(() => fixture.Proxy.Cached(string.Empty));
                Assert.That(fixture.State.Calls, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies asynchronous contracts fail through task completion without target execution
        /// </summary>
        /// <returns>Completion after task-shaped argument validation</returns>
        [Test]
        public async Task Given_AsyncContract_When_NullProvided_Should_ReturnOriginalArgumentFailure()
        {
            using (var fixture = new Fixture())
            {
                try
                {
                    await fixture.Proxy.ReadAsync(null);
                    Assert.Fail("Null contract input reached the target");
                }
                catch (ArgumentNullException failure)
                {
                    Assert.That(failure.ParamName, Is.EqualTo("value"));
                }

                Assert.That(fixture.State.Calls, Is.Zero);
            }
        }

        /// <summary>
        /// Verifies warmed nullable value checks create no per-call managed allocations
        /// </summary>
        [Test]
        public void Given_NullableValueContract_When_Warmed_Should_ValidateWithoutBoxingAllocations()
        {
            using (var fixture = new Fixture())
            {
                for (var index = 0; index < 5000; index++)
                {
                    fixture.Proxy.ReadNullable(7);
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                var sum = 0;
                for (var index = 0; index < 10000; index++)
                {
                    sum += fixture.Proxy.ReadNullable(7);
                }

                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.That(sum, Is.EqualTo(70000));
                Assert.That(allocated, Is.Zero);
            }
        }

        /// <summary>
        /// Owns an isolated generated service with automatic parameter contracts
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private readonly ServiceProvider Services;

            /// <summary>
            /// Initializes target and cache registrations
            /// </summary>
            public Fixture()
            {
                this.State = new ContractState();
                var services = new ServiceCollection().AddSingleton(this.State);
                services.EnableSimpleProxy(configuration => configuration.AddInterceptor<CacheAttribute, CacheInterceptor>());
                services.AddTransientWithProxy<IParameterContractService, ContractTarget>();
                this.Services = services.BuildServiceProvider();
                this.Proxy = this.Services.GetRequiredService<IParameterContractService>();
            }

            /// <summary>
            /// Gets the generated service
            /// </summary>
            public IParameterContractService Proxy { get; }

            /// <summary>
            /// Gets target execution observations
            /// </summary>
            public ContractState State { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                this.Services.Dispose();
            }
        }

        /// <summary>
        /// Counts target execution after input validation
        /// </summary>
        private sealed class ContractState
        {
            public int Calls;
        }

        /// <summary>
        /// Implements validated operations without duplicating boundary checks
        /// </summary>
        private sealed class ContractTarget : IParameterContractService
        {
            private readonly ContractState State;
            private string? CurrentName;

            /// <summary>
            /// Initializes target execution observations
            /// </summary>
            /// <param name="state">Call observations</param>
            public ContractTarget(ContractState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public string? Name
            {
                get => this.CurrentName;
                set
                {
                    this.State.Calls++;
                    this.CurrentName = value;
                }
            }

            /// <inheritdoc/>
            public int Read(string? value)
            {
                this.State.Calls++;
                return value!.Length;
            }

            /// <inheritdoc/>
            public int ReadNonempty(string? value) => this.Read(value);

            /// <inheritdoc/>
            public int ReadNullable(int? value)
            {
                this.State.Calls++;
                return value.GetValueOrDefault();
            }

            /// <inheritdoc/>
            public T? Generic<T>(T? value)
            {
                this.State.Calls++;
                return value;
            }

            /// <inheritdoc/>
            public int Implementation([NotEmpty] string? value) => this.Read(value);

            /// <inheritdoc/>
            public string Cached(string value)
            {
                this.State.Calls++;
                return value;
            }

            /// <inheritdoc/>
            public Task<int> ReadAsync(string? value) => Task.FromResult(this.Read(value));
        }
    }
}
