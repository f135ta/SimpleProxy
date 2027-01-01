#pragma warning disable CA1861 // Keep expected arrays local to independent test cases
namespace SimpleProxy.Tests.Metadata
{
    using System;
    using System.Collections.Generic;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies metadata selection on generated accessors and repeated aspect bindings
    /// </summary>
    public sealed class GeneratedMetadataTests
    {
        /// <summary>
        /// Verifies multiple attributes of the same allowed type retain separate bindings
        /// </summary>
        [Test]
        public void Given_RepeatedAttributes_When_Called_Should_ExecuteEveryDeclaredSelection()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.Repeated(), Is.EqualTo(42));
                Assert.That(fixture.State.Selections, Is.EqualTo(new[] { "contract.one", "contract.two" }));
            }
        }

        /// <summary>
        /// Verifies implementation property annotations override contract annotations on both accessors
        /// </summary>
        [Test]
        public void Given_AnnotatedProperty_When_Accessed_Should_UseImplementationSelectionGroup()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Value = 7;
                Assert.That(fixture.Proxy.Value, Is.EqualTo(7));
                Assert.That(fixture.State.Selections, Is.EqualTo(new[] { "implementation.one", "implementation.two", "implementation.one", "implementation.two" }));
            }
        }

        /// <summary>
        /// Verifies event annotations select both subscription and unsubscription operations
        /// </summary>
        [Test]
        public void Given_AnnotatedEvent_When_Subscribed_Should_InterceptBothAccessors()
        {
            using (var fixture = new Fixture())
            {
                Action handler = () => { };
                fixture.Proxy.Changed += handler;
                fixture.Proxy.Changed -= handler;
                Assert.That(fixture.State.Selections, Is.EqualTo(new[] { "contract.event", "contract.event" }));
            }
        }

        /// <summary>
        /// Verifies inherited implementation property annotations retain implementation precedence
        /// </summary>
        [Test]
        public void Given_OverriddenProperty_When_BaseAnnotated_Should_UseInheritedImplementationAnnotation()
        {
            using (var fixture = new Fixture())
            {
                fixture.Proxy.Inherited = 9;
                Assert.That(fixture.Proxy.Inherited, Is.EqualTo(9));
                Assert.That(fixture.State.Selections, Is.EqualTo(new[] { "base.property", "base.property" }));
            }
        }

        /// <summary>
        /// Owns one generated metadata scenario
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private readonly ServiceProvider Services;

            /// <summary>
            /// Initializes metadata selection and target registration
            /// </summary>
            public Fixture()
            {
                this.State = new SelectionState();
                var services = new ServiceCollection().AddSingleton(this.State);
                services.EnableSimpleProxy(configuration => configuration.AddInterceptor<SelectionAttribute, SelectionAspect>());
                services.AddScopedWithProxy<IMetadataContract, Target>();
                this.Services = services.BuildServiceProvider();
                this.Proxy = this.Services.GetRequiredService<IMetadataContract>();
            }

            /// <summary>
            /// Gets the generated interface proxy
            /// </summary>
            public IMetadataContract Proxy { get; }

            /// <summary>
            /// Gets observed annotation identities
            /// </summary>
            public SelectionState State { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                this.Services.Dispose();
            }
        }

        /// <summary>
        /// Records annotation identities in actual entry order
        /// </summary>
        private sealed class SelectionState
        {
            public readonly List<string> Selections = new List<string>();
        }

        /// <summary>
        /// Records each binding's own annotation rather than only the first metadata attribute
        /// </summary>
        private sealed class SelectionAspect : MethodAspect
        {
            private readonly SelectionState State;

            /// <summary>
            /// Initializes selection observations
            /// </summary>
            /// <param name="state">Annotation observations</param>
            public SelectionAspect(SelectionState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Selections.Add(((SelectionAttribute)(invocation.GetOwningAttribute() ?? throw new AssertionException("The selection aspect requires its owning annotation"))).Name);
            }
        }

        /// <summary>
        /// Supplies inherited implementation metadata
        /// </summary>
        private abstract class MetadataBase
        {
            /// <summary>
            /// Gets or sets a property annotated by its base implementation
            /// </summary>
            [Selection("base.property")]
            public virtual int Inherited { get; set; }

        }

        /// <summary>
        /// Supplies repeated implementation property annotations and ordinary event accessors
        /// </summary>
        private sealed class Target : MetadataBase, IMetadataContract
        {
            // Accessor metadata is exercised without raising the target event
            // ReSharper disable once NotAccessedField.Local
            private Action Handlers;

            /// <inheritdoc/>
            [Selection("implementation.one")]
            [Selection("implementation.two")]
            public int Value { get; set; }

            // The explicit override verifies inherited annotations on overriding accessors
            // ReSharper disable once RedundantOverriddenMember
            /// <inheritdoc/>
            public override int Inherited
            {
                get => base.Inherited;
                set => base.Inherited = value;
            }

            /// <inheritdoc/>
            public event Action Changed
            {
                add => this.Handlers += value;
                remove => this.Handlers -= value;
            }

            /// <inheritdoc/>
            public int Repeated() => 42;
        }
    }
}
#pragma warning restore CA1861
