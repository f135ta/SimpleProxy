#pragma warning disable CA1861 // Keep expected arrays local to independent test cases
#nullable enable

namespace SimpleProxy.Tests.Contracts
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Threading.Tasks;
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies generated contract fidelity through actual compiled consumer code
    /// </summary>
    public sealed class GeneratedContractTests
    {
        /// <summary>
        /// Verifies properties, indexers and events retain target behaviour and invoke aspects
        /// </summary>
        [Test]
        public void Given_AccessorContract_When_Used_Should_PreservePropertiesIndexersAndEvents()
        {
            using (var fixture = new Fixture())
            {
                var proxy = fixture.Proxy;
                proxy.Name = "name";
                proxy[4] = "indexed";
                Assert.That(proxy.Name, Is.EqualTo("name"));
                Assert.That(proxy[4], Is.EqualTo("indexed"));
                var observed = 0;
                Action<int> listener = value => observed = value;
                proxy.Changed += listener;
                proxy.Raise(7);
                proxy.Changed -= listener;
                proxy.Raise(9);
                Assert.That(observed, Is.EqualTo(7));
                Assert.That(fixture.Recorder.Names, Does.Contain("set_Name"));
                Assert.That(fixture.Recorder.Names, Does.Contain("get_Item"));
                Assert.That(fixture.Recorder.Names, Does.Contain("add_Changed"));
                Assert.That(fixture.Recorder.Names, Does.Contain("remove_Changed"));
            }
        }

        /// <summary>
        /// Verifies generic constraints, nested type metadata and closed method identity
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_GenericMethods_When_Called_Should_PreserveTypesConstraintsAndClosedMetadata()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Maybe<string>(null), Is.Null);
                Assert.That(fixture.Proxy.Maybe(42), Is.EqualTo(42));
                Assert.That(fixture.Proxy.Reference<string>(null), Is.Null);
                Assert.That(await fixture.Proxy.GenericAsync("value"), Is.EqualTo("value"));
                Assert.That(fixture.Recorder.LastMethod!.GetGenericArguments(), Is.EqualTo(new[] { typeof(string) }));
                var values = new List<int[]> { new[] { 1, 2 } };
                Assert.That(fixture.Proxy.Nested(values), Is.SameAs(values));
                Assert.That(fixture.Proxy.Create<List<int>>(), Is.Empty);
            }
        }

        /// <summary>
        /// Verifies ref/out updates from targets and completion hooks reach callers
        /// </summary>
        [Test]
        public void Given_ReferenceArguments_When_TargetCompletes_Should_CopyBackTargetAndAspectChanges()
        {
            using (var fixture = new Fixture())
            {
                var value = 5;
                var offset = 3;
                fixture.Proxy.Change(ref value, out var text, in offset);
                Assert.That(value, Is.EqualTo(18));
                Assert.That(text, Is.EqualTo("target.aspect"));
                Assert.That(offset, Is.EqualTo(3));
            }
        }

        /// <summary>
        /// Verifies target reference updates remain visible when the operation throws
        /// </summary>
        [Test]
        public void Given_ReferenceArguments_When_TargetThrows_Should_CopyBackBeforePropagatingFailure()
        {
            using (var fixture = new Fixture())
            {
                var value = 5;
                var text = "initial";
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<InvalidOperationException>(() => fixture.Proxy.ChangeThenFail(ref value, out text));
                Assert.That(value, Is.EqualTo(12));
                Assert.That(text, Is.EqualTo("before failure"));
            }
        }

        /// <summary>
        /// Verifies conflicting inherited signatures and default implementations dispatch correctly
        /// </summary>
        [Test]
        public void Given_InheritedConflictAndDefault_When_Called_Should_DispatchDeclaredInterface()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(((IIntegerAopContract)fixture.Proxy).Convert("text"), Is.EqualTo(4));
                Assert.That(((IStringAopContract)fixture.Proxy).Convert("text"), Is.EqualTo("text"));
                Assert.That(fixture.Proxy.Default(5), Is.EqualTo(7));
            }
        }

        /// <summary>
        /// Owns a compiled advanced proxy and isolated aspect observations
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private readonly ServiceProvider Services;

            /// <summary>
            /// Initializes an advanced interface target and generated proxy
            /// </summary>
            public Fixture()
            {
                this.Recorder = new ContractRecorder();
                this.Services = new ServiceCollection().AddSingleton(this.Recorder).BuildServiceProvider();
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<ContractAspect>();
                this.Proxy = new AdvancedProxyAspect<IAdvancedAopContract>(new Target(), this.Services, configuration);
            }

            /// <summary>
            /// Gets the generated proxy through its consumer contract
            /// </summary>
            public IAdvancedAopContract Proxy { get; }

            /// <summary>
            /// Gets metadata observations
            /// </summary>
            public ContractRecorder Recorder { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                ((IDisposable)this.Proxy).Dispose();
                this.Services.Dispose();
            }
        }

        /// <summary>
        /// Records contract operation metadata independently of generated internals
        /// </summary>
        private sealed class ContractRecorder
        {
            public readonly List<string> Names = new List<string>();
            public MethodInfo? LastMethod;
        }

        /// <summary>
        /// Observes method identities and updates reference arguments after successful completion
        /// </summary>
        private sealed class ContractAspect : MethodAspect
        {
            private readonly ContractRecorder Recorder;

            /// <summary>
            /// Initializes contract observations
            /// </summary>
            /// <param name="recorder">Operation recorder</param>
            public ContractAspect(ContractRecorder recorder)
            {
                this.Recorder = recorder;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.Recorder.Names.Add(invocation.Site.Name);
                this.Recorder.LastMethod = invocation.GetExecutingMethodInfo();
            }

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                if (invocation.Site.Name == nameof(IAdvancedAopContract.Change))
                {
                    invocation.SetParameterValue(0, invocation.GetParameterValue<int>(0) + 10);
                    invocation.SetParameterValue(1, invocation.GetParameterValue<string>(1) + ".aspect");
                }
            }
        }

        /// <summary>
        /// Implements explicit conflicting methods and accessor state for fidelity checks
        /// </summary>
        private sealed class Target : IAdvancedAopContract
        {
            private readonly Dictionary<int, string?> Values = new Dictionary<int, string?>();

            /// <inheritdoc/>
            public string? Name { get; set; }

            /// <inheritdoc/>
            public string? this[int index]
            {
                get => this.Values.TryGetValue(index, out var value) ? value : null;
                set => this.Values[index] = value;
            }

            /// <inheritdoc/>
            public event Action<int>? Changed;

            /// <inheritdoc/>
            public void Raise(int value)
            {
                this.Changed?.Invoke(value);
            }

            /// <inheritdoc/>
            public T? Maybe<T>(T? value) => value;

            /// <inheritdoc/>
            public T? Reference<T>(T? value) where T : class => value;

            /// <inheritdoc/>
            public Task<TTarget> GenericAsync<TTarget>(TTarget value) where TTarget : notnull => Task.FromResult(value);

            /// <inheritdoc/>
            public List<T[]> Nested<T>(List<T[]> values) where T : struct => values;

            /// <inheritdoc/>
            public T Create<T>() where T : class, new() => new T();

            /// <inheritdoc/>
            public void Change(ref int value, out string text, in int offset)
            {
                value += offset;
                text = "target";
            }

            /// <inheritdoc/>
            public void ChangeThenFail(ref int value, out string text)
            {
                value = 12;
                text = "before failure";
                throw new InvalidOperationException("Target reference failure");
            }

            /// <inheritdoc/>
            int IIntegerAopContract.Convert(string value) => value.Length;

            /// <inheritdoc/>
            string IStringAopContract.Convert(string value) => value;
        }
    }
}
#pragma warning restore CA1861
