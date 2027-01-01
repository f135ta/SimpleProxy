namespace SimpleProxy.Tests.Ownership
{
    using System;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;
    using Core.Aop;
    using Extensions;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;

    /// <summary>
    /// Verifies created targets and aspect dependencies retain correct ownership on every resolution path
    /// </summary>
    public sealed class GeneratedOwnershipTests
    {
        /// <summary>
        /// Verifies explicit wrapper disposal and later scope disposal release a target only once
        /// </summary>
        [Test]
        public void Given_OwnedScopedTarget_When_ProxyAndScopeDisposed_Should_DisposeTargetOnce()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddScopedWithProxy<IOwnershipContract, OwnedTarget>();
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<IOwnershipContract>();
                    Assert.That(proxy.GetType().Assembly, Is.EqualTo(typeof(GeneratedOwnershipTests).Assembly));
                    ((IDisposable)proxy).Dispose();
                    ((IDisposable)proxy).Dispose();
                    Assert.That(state.SyncDisposals, Is.EqualTo(1));
                    Assert.Throws<ObjectDisposedException>(() => proxy.GetId());
                }

                Assert.That(state.SyncDisposals, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies targets remain tracked when aspect binding throws during proxy creation
        /// </summary>
        [Test]
        public void Given_BindingFailure_When_ResolutionFails_Should_ReleaseTrackedTargetAtScopeEnd()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(configuration => configuration.AddGlobalAspect<AwaitedOnlyAspect>());
            services.AddScopedWithProxy<IOwnershipContract, OwnedTarget>();
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    // NUnit executes this delegate before the enclosing resource scope ends
                    // ReSharper disable once AccessToDisposedClosure
                    Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<IOwnershipContract>());
                    Assert.That(state.Created, Is.EqualTo(1));
                    Assert.That(state.SyncDisposals, Is.Zero);
                }

                Assert.That(state.SyncDisposals, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies a rejected synchronous disposal attempt does not prevent later asynchronous cleanup
        /// </summary>
        /// <returns>Completion after asynchronous scope cleanup</returns>
        [Test]
        public async Task Given_AsyncOnlyTarget_When_SyncDisposalRejected_Should_AllowLaterAsyncDisposal()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddScopedWithProxy<IOwnershipContract, AsyncOnlyTarget>();
            await using (var provider = services.BuildServiceProvider())
            {
                await using (var scope = provider.CreateAsyncScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<IOwnershipContract>();
                    // NUnit executes this delegate before the enclosing resource scope ends
                    // ReSharper disable once AccessToDisposedClosure
                    Assert.Throws<InvalidOperationException>(() => ((IDisposable)proxy).Dispose());
                    Assert.That(state.AsyncDisposals, Is.Zero);
                    Assert.That(proxy.GetId(), Is.Not.EqualTo(Guid.Empty));
                    await ((IAsyncDisposable)proxy).DisposeAsync();
                    ((IDisposable)proxy).Dispose();
                    Assert.That(state.AsyncDisposals, Is.EqualTo(1));
                }

                Assert.That(state.AsyncDisposals, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies scope cleanup awaits a genuinely incomplete target disposal operation
        /// </summary>
        /// <returns>Completion after releasing the target disposal gate</returns>
        [Test]
        public async Task Given_SuspendedTargetDisposal_When_ScopeEnds_Should_AwaitTargetCleanup()
        {
            var state = new OwnershipState();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            state.Release = gate.Task;
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddScopedWithProxy<IOwnershipContract, AsyncOnlyTarget>();
            await using (var provider = services.BuildServiceProvider())
            {
                var scope = provider.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<IOwnershipContract>();
                var cleanup = scope.DisposeAsync().AsTask();
                Assert.That(cleanup.IsCompleted, Is.False);
                Assert.That(state.AsyncDisposals, Is.EqualTo(1));
                gate.SetResult();
                await cleanup;
                Assert.That(state.AsyncDisposals, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies asynchronous provider disposal prefers a target's asynchronous release implementation
        /// </summary>
        /// <returns>Completion after root provider disposal</returns>
        [Test]
        public async Task Given_DualDisposableTarget_When_ProviderDisposedAsync_Should_UseAsyncCleanupOnce()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddSingletonWithProxy<IOwnershipContract, OwnedTarget>();
            await using (var provider = services.BuildServiceProvider())
            {
                provider.GetRequiredService<IOwnershipContract>();
            }

            Assert.That(state.AsyncDisposals, Is.EqualTo(1));
            Assert.That(state.SyncDisposals, Is.Zero);
        }

        /// <summary>
        /// Verifies separate registrations of one contract do not share hidden ownership handles
        /// </summary>
        [Test]
        public void Given_DuplicateContractRegistrations_When_Enumerated_Should_CreateAndReleaseDistinctTargets()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddScopedWithProxy<IOwnershipContract, OwnedTarget>();
            services.AddScopedWithProxy<IOwnershipContract, OwnedTarget>();
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var proxies = scope.ServiceProvider.GetServices<IOwnershipContract>().ToArray();
                    Assert.That(proxies.Length, Is.EqualTo(2));
                    Assert.That(proxies[0].GetId(), Is.Not.EqualTo(proxies[1].GetId()));
                }

                Assert.That(state.Created, Is.EqualTo(2));
                Assert.That(state.SyncDisposals, Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies wrapper disposal does not dispose a container-owned shared aspect prematurely
        /// </summary>
        [Test]
        public void Given_ScopedDisposableAspect_When_ProxyDisposed_Should_LeaveAspectOwnedByContainer()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state).AddScoped<DisposableAspect>();
            services.EnableSimpleProxy(configuration => configuration.AddGlobalAspect<DisposableAspect>());
            services.AddScopedWithProxy<IOwnershipContract, OwnedTarget>();
            using (var provider = services.BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<IOwnershipContract>();
                    ((IDisposable)proxy).Dispose();
                    Assert.That(state.SyncDisposals, Is.EqualTo(1));
                    Assert.That(state.AspectDisposals, Is.Zero);
                }

                Assert.That(state.AspectDisposals, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies root singleton creation cannot capture scoped aspect dependencies silently
        /// </summary>
        [Test]
        public void Given_SingletonProxyWithScopedAspect_When_Validated_Should_RejectScopeCapture()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state).AddScoped<DisposableAspect>();
            services.EnableSimpleProxy(configuration => configuration.AddGlobalAspect<DisposableAspect>());
            services.AddSingletonWithProxy<IOwnershipContract, OwnedTarget>();
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true
            }))
            {
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IOwnershipContract>());
            }

            Assert.That(state.SyncDisposals, Is.EqualTo(1));
        }

        /// <summary>
        /// Verifies long-lived providers do not retain transient wrappers which own no disposable target
        /// </summary>
        [Test]
        public void Given_NondisposableTransientTargets_When_NoLongerReferenced_Should_BeCollectibleBeforeProviderDisposal()
        {
            var state = new OwnershipState();
            var services = new ServiceCollection().AddSingleton(state);
            services.EnableSimpleProxy(_ => { });
            services.AddTransientWithProxy<IOwnershipContract, PlainTarget>();
            using (var provider = services.BuildServiceProvider())
            {
                var references = Enumerable.Range(0, 32).Select(_ => ResolveWeakReference(provider)).ToArray();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
                Assert.That(references.All(reference => !reference.IsAlive), Is.True);
                Assert.That(state.Created, Is.EqualTo(32));
                Assert.That(state.SyncDisposals, Is.Zero);
            }
        }

        /// <summary>
        /// Resolves a proxy without leaving a live local on the caller's stack during collection
        /// </summary>
        /// <param name="services">Long-lived dependency provider</param>
        /// <returns>Weak observation of the resolved transient</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference ResolveWeakReference(IServiceProvider services) => new WeakReference(services.GetRequiredService<IOwnershipContract>());

        /// <summary>
        /// Holds independent creation and cleanup observations for one container
        /// </summary>
        private sealed class OwnershipState
        {
            public int Created;
            public int SyncDisposals;
            public int AsyncDisposals;
            public int AspectDisposals;
            public Task Release = Task.CompletedTask;
        }

        /// <summary>
        /// Provides both disposal paths without hiding duplicate cleanup calls
        /// </summary>
        private sealed class OwnedTarget : IOwnershipContract, IDisposable, IAsyncDisposable
        {
            private readonly OwnershipState State;
            private readonly Guid Id = Guid.NewGuid();

            /// <summary>
            /// Records target creation
            /// </summary>
            /// <param name="state">Cleanup observations</param>
            public OwnedTarget(OwnershipState state)
            {
                this.State = state;
                state.Created++;
            }

            /// <inheritdoc/>
            public Guid GetId() => this.Id;

            /// <inheritdoc/>
            public void Dispose()
            {
                this.State.SyncDisposals++;
            }

            /// <inheritdoc/>
            public ValueTask DisposeAsync()
            {
                this.State.AsyncDisposals++;
                return ValueTask.CompletedTask;
            }
        }

        /// <summary>
        /// Requires no ownership tracking beyond its ordinary managed lifetime
        /// </summary>
        private sealed class PlainTarget : IOwnershipContract
        {
            private readonly Guid Id = Guid.NewGuid();

            /// <summary>
            /// Records creation of a target without cleanup resources
            /// </summary>
            /// <param name="state">Creation observations</param>
            public PlainTarget(OwnershipState state)
            {
                state.Created++;
            }

            /// <inheritdoc/>
            public Guid GetId() => this.Id;
        }

        /// <summary>
        /// Provides an asynchronous-only target with deterministic cleanup suspension
        /// </summary>
        private sealed class AsyncOnlyTarget : IOwnershipContract, IAsyncDisposable
        {
            private readonly OwnershipState State;
            private readonly Guid Id = Guid.NewGuid();

            /// <summary>
            /// Records asynchronous-only target creation
            /// </summary>
            /// <param name="state">Cleanup observations and release gate</param>
            public AsyncOnlyTarget(OwnershipState state)
            {
                this.State = state;
                state.Created++;
            }

            /// <inheritdoc/>
            public Guid GetId() => this.Id;

            /// <inheritdoc/>
            public async ValueTask DisposeAsync()
            {
                this.State.AsyncDisposals++;
                await this.State.Release.ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Rejects synchronous binding after the target has already been created
        /// </summary>
        private sealed class AwaitedOnlyAspect : AsyncMethodAspect
        {
        }

        /// <summary>
        /// Exposes container ownership of explicitly registered aspect lifetimes
        /// </summary>
        private sealed class DisposableAspect : MethodAspect, IDisposable
        {
            private readonly OwnershipState State;

            /// <summary>
            /// Records aspect lifetime completion
            /// </summary>
            /// <param name="state">Cleanup observations</param>
            public DisposableAspect(OwnershipState state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                this.State.AspectDisposals++;
            }
        }
    }
}
