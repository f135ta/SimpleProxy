#pragma warning disable CA1861 // Keep expected arrays local to independent test cases
#nullable enable

namespace SimpleProxy.Tests.Aop
{
    using Configuration;
    using Core.Aop;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies complete aspect lifecycles through compiled generated proxies
    /// </summary>
    public sealed class GeneratedAopTests
    {
        /// <summary>
        /// Verifies typed mutation reaches the target and result replacement reaches the caller
        /// </summary>
        [Test]
        public void Given_MutatingAspect_When_SynchronousCall_Should_ChangeArgumentsAndResult()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.Mutate = true;
                Assert.That(fixture.Proxy.Echo(5), Is.EqualTo(16));
                Assert.That(fixture.Target.LastValue, Is.EqualTo(6));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "after", "finally" }));
            }
        }

        /// <summary>
        /// Verifies bypass retains completion hooks while skipping the target
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_Bypass_When_TaskAndValueTaskCalls_Should_ReturnLogicalReplacement()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.Bypass = true;
                Assert.That(await fixture.Proxy.CompletedAsync(5), Is.EqualTo(90));
                Assert.That(await fixture.Proxy.InlineAsync(5), Is.EqualTo(90));
                Assert.That(fixture.Target.Calls, Is.Zero);
                Assert.That(fixture.State.Events.Count(entry => entry == "finally"), Is.EqualTo(2));
            }
        }

        /// <summary>
        /// Verifies a completed task remains the exact target task when hooks only observe
        /// </summary>
        [Test]
        public void Given_ObservingAspect_When_CompletedTask_Should_ReuseTargetTask()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(fixture.Proxy.CompletedAsync(5), Is.SameAs(fixture.Target.Completed));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "after", "finally" }));
            }
        }

        /// <summary>
        /// Verifies a completed source-backed value task is consumed exactly once
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_SingleConsumptionSource_When_CompletedValueTask_Should_ReadSourceOnce()
        {
            using (var fixture = new Fixture())
            {
                Assert.That(await fixture.Proxy.ReadOnceAsync(), Is.EqualTo(42));
                Assert.That(fixture.Target.SourceReads, Is.EqualTo(1));
            }
        }

        /// <summary>
        /// Verifies suspended result operations complete their hooks before exposing replacement results
        /// </summary>
        /// <param name="valueTask">Whether to exercise the value-task pipeline</param>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_SuspendedTarget_When_ResultCompletes_Should_ReplaceLogicalResult(bool valueTask)
        {
            using (var fixture = new Fixture())
            {
                fixture.State.Mutate = true;
                var pending = valueTask ? fixture.Proxy.PendingValueAsync(5).AsTask() : fixture.Proxy.PendingAsync(5);
                Assert.That(pending.IsCompleted, Is.False);
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before" }));
                fixture.Target.Completion.SetResult(20);
                Assert.That(await pending, Is.EqualTo(30));
                Assert.That(fixture.Target.LastValue, Is.EqualTo(6));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "after", "finally" }));
            }
        }

        /// <summary>
        /// Verifies suspended operations without results retain complete lifecycle ordering
        /// </summary>
        /// <param name="valueTask">Whether to exercise the value-task pipeline</param>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_SuspendedVoidTarget_When_Completed_Should_RunCompletionAndCleanup(bool valueTask)
        {
            using (var fixture = new Fixture())
            {
                var pending = valueTask ? fixture.Proxy.RunValueAsync(5).AsTask() : fixture.Proxy.RunAsync(5);
                Assert.That(pending.IsCompleted, Is.False);
                fixture.Target.Completion.SetResult(20);
                await pending;
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "after", "finally" }));
            }
        }

        /// <summary>
        /// Verifies target errors preserve identity and always run failure and cleanup hooks
        /// </summary>
        [Test]
        public void Given_TargetFailure_When_SynchronousCall_Should_PreserveFailureAndCleanUp()
        {
            using (var fixture = new Fixture())
            {
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                var failure = Assert.Throws<InvalidOperationException>(() => fixture.Proxy.Fail(5));
                Assert.That(failure, Is.SameAs(fixture.Target.Failure));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies explicit exception recovery supplies the caller result
        /// </summary>
        [Test]
        public void Given_RecoveryAspect_When_TargetFails_Should_ReturnRecoveredResult()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.Recover = true;
                Assert.That(fixture.Proxy.Fail(5), Is.EqualTo(75));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies error translation retains the original error as its cause
        /// </summary>
        [Test]
        public void Given_TranslatingAspect_When_TargetFails_Should_PropagateTranslatedFailure()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.Translate = true;
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                var failure = Assert.Throws<ApplicationException>(() => fixture.Proxy.Fail(5));
                Assert.That(failure!.InnerException, Is.SameAs(fixture.Target.Failure));
            }
        }

        /// <summary>
        /// Verifies cleanup errors retain the target error rather than replacing it silently
        /// </summary>
        [Test]
        public void Given_TargetAndCleanupFailure_When_CallFails_Should_AggregateBothFailures()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.FailCleanup = true;
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                var failure = Assert.Throws<AggregateException>(() => fixture.Proxy.Fail(5));
                Assert.That(failure!.InnerExceptions[0], Is.SameAs(fixture.Target.Failure));
                Assert.That(failure.InnerExceptions[1].Message, Is.EqualTo("Cleanup failure"));
            }
        }

        /// <summary>
        /// Verifies failing entry hooks clean up even when the target never starts
        /// </summary>
        [Test]
        public void Given_EntryFailure_When_CallStarts_Should_CleanEnteredAspectWithoutCallingTarget()
        {
            using (var fixture = new Fixture())
            {
                fixture.State.FailBefore = true;
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<ApplicationException>(() => fixture.Proxy.Echo(5));
                Assert.That(fixture.Target.Calls, Is.Zero);
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies cancellation remains cancellation and retains its token
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_CanceledTarget_When_TaskRuns_Should_PreserveCanceledStatusAndToken()
        {
            using (var fixture = new Fixture())
            {
                using (var cancellation = new CancellationTokenSource())
                {
                    // Cancellation must run inline before the test observes the pending operation
                    // ReSharper disable once MethodHasAsyncOverload
                    cancellation.Cancel();
                    var pending = fixture.Proxy.CancelAsync(cancellation.Token);
                    try
                    {
                        await pending;
                        Assert.Fail("Canceled task completed successfully");
                    }
                    catch (OperationCanceledException failure)
                    {
                        Assert.That(failure.CancellationToken, Is.EqualTo(cancellation.Token));
                    }

                    Assert.That(pending.IsCanceled, Is.True);
                    Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
                }
            }
        }

        /// <summary>
        /// Verifies awaited entry blocks target execution without blocking the calling thread
        /// </summary>
        /// <param name="valueTask">Whether to exercise the value-task pipeline</param>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [TestCase(false)]
        [TestCase(true)]
        public async Task Given_AwaitedEntry_When_GateClosed_Should_DelayTargetUntilEntryCompletes(bool valueTask)
        {
            using (var fixture = new Fixture(true))
            {
                fixture.State.Mutate = true;
                var pending = valueTask ? fixture.Proxy.InlineAsync(5).AsTask() : fixture.Proxy.CompletedAsync(5);
                Assert.That(fixture.Target.Calls, Is.Zero);
                Assert.That(pending.IsCompleted, Is.False);
                fixture.State.EntryGate.SetResult();
                Assert.That(await pending, Is.EqualTo(valueTask ? 16 : 1244));
                Assert.That(fixture.Target.LastValue, Is.EqualTo(6));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "after", "finally" }));
            }
        }

        /// <summary>
        /// Verifies asynchronous entry failures retain pre-await state and clean the entered aspect
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_AwaitedEntryFailure_When_GateOpens_Should_RetainStateAndRunCleanup()
        {
            using (var fixture = new Fixture(true))
            {
                fixture.State.FailBefore = true;
                var pending = fixture.Proxy.InlineAsync(5).AsTask();
                fixture.State.EntryGate.SetResult();
                try
                {
                    await pending;
                    Assert.Fail("Entry failure was lost");
                }
                catch (ApplicationException failure)
                {
                    Assert.That(failure.Message, Is.EqualTo("Entry failure"));
                }

                Assert.That(fixture.Target.Calls, Is.Zero);
                Assert.That(fixture.State.CleanupValues, Is.EqualTo(new[] { 5 }));
                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies concurrent suspended calls never share mutable invocation context or temporary state
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_ConcurrentCalls_When_EntryResumes_Should_KeepInvocationStateIsolated()
        {
            using (var fixture = new Fixture(true))
            {
                var pending = Enumerable.Range(1, 64).Select(value => fixture.Proxy.InlineAsync(value).AsTask()).ToArray();
                Assert.That(fixture.State.Contexts.Distinct().Count(), Is.EqualTo(64));
                fixture.State.EntryGate.SetResult();
                Assert.That(await Task.WhenAll(pending), Is.EqualTo(Enumerable.Range(1, 64)));
                Assert.That(fixture.State.CleanupValues.OrderBy(value => value), Is.EqualTo(Enumerable.Range(1, 64)));
            }
        }

        /// <summary>
        /// Verifies disposed generated proxies reject calls through their direct empty-plan path
        /// </summary>
        [Test]
        public void Given_DisposedProxy_When_UninterceptedCall_Should_RejectUseAfterDisposal()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                IGeneratedAopService proxy = new LifecycleProxyAspect<GeneratedAopService>(new GeneratedAopService(), services, new SimpleProxyConfiguration());
                ((IDisposable)proxy).Dispose();
                Assert.Throws<ObjectDisposedException>(() => proxy.Echo(5));
            }
        }

        /// <summary>
        /// Verifies awaited aspects cannot be bound to synchronous methods accidentally
        /// </summary>
        [Test]
        public void Given_AsyncAspectOnSyncMethod_When_ProxyCreated_Should_RejectInvalidBinding()
        {
            using (var services = new ServiceCollection().AddSingleton(new Behavior()).BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<AwaitedAspect>();
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                Assert.Throws<InvalidOperationException>(() => _ = new LifecycleProxyAspect<GeneratedAopService>(new GeneratedAopService(), services, configuration));
            }
        }

        /// <summary>
        /// Verifies interface method annotations select aspects and implementation metadata takes precedence
        /// </summary>
        [Test]
        public void Given_ContractAndImplementationAttributes_When_Called_Should_UseImplementationPrecedence()
        {
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddAspect<AopOffsetAttribute, MetadataAspect>();
                IGeneratedAopService proxy = new LifecycleProxyAspect<GeneratedAopService>(new GeneratedAopService(), services, configuration);
                Assert.That(proxy.Echo(5), Is.EqualTo(12));
                Assert.That(proxy.Annotated(5), Is.EqualTo(13));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies priority ordering controls entry and successful completion while cleanup always unwinds
        /// </summary>
        /// <param name="order">Successful completion ordering policy</param>
        [TestCase(AspectOrder.Nested)]
        [TestCase(AspectOrder.Sequential)]
        public void Given_MultipleAspects_When_Called_Should_ApplyConfiguredOrdering(AspectOrder order)
        {
            var state = new Behavior();
            using (var services = new ServiceCollection().AddSingleton(state).BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<SecondAspect>(order: 20).AddGlobalAspect<FirstAspect>(order: 10).WithAspectOrder(order);
                IGeneratedAopService proxy = new LifecycleProxyAspect<GeneratedAopService>(new GeneratedAopService(), services, configuration);
                Assert.That(proxy.Echo(5), Is.EqualTo(5));
                var after = order == AspectOrder.Nested ? new[] { "second.after", "first.after" } : new[] { "first.after", "second.after" };
                Assert.That(state.Events, Is.EqualTo(new[] { "first.before", "second.before" }.Concat(after).Concat(new[] { "second.finally", "first.finally" })));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies failure handling and cleanup across all asynchronous return shapes
        /// </summary>
        /// <param name="shape">Task return shape</param>
        /// <param name="awaitedAspect">Whether aspect hooks also await</param>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [TestCase(AsyncReturnShape.Task, false)]
        [TestCase(AsyncReturnShape.Value, false)]
        [TestCase(AsyncReturnShape.VoidTask, false)]
        [TestCase(AsyncReturnShape.VoidValue, false)]
        [TestCase(AsyncReturnShape.Task, true)]
        [TestCase(AsyncReturnShape.Value, true)]
        [TestCase(AsyncReturnShape.VoidTask, true)]
        [TestCase(AsyncReturnShape.VoidValue, true)]
        public async Task Given_SuspendedFailure_When_TargetFails_Should_RunExceptionAndCleanup(AsyncReturnShape shape, bool awaitedAspect)
        {
            using (var fixture = new Fixture(awaitedAspect))
            {
                fixture.State.EntryGate.SetResult();
                var pending = InvokePending(fixture, shape);
                fixture.Target.Completion.SetException(fixture.Target.Failure);
                try
                {
                    await pending;
                    Assert.Fail("Target failure was lost");
                }
                catch (InvalidOperationException failure)
                {
                    Assert.That(failure, Is.SameAs(fixture.Target.Failure));
                }

                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies awaited completion and cleanup hooks both delay caller completion
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_AwaitedCompletionAndCleanup_When_TargetCompletes_Should_AwaitEveryHook()
        {
            using (var fixture = new Fixture(true))
            {
                fixture.State.EntryGate.SetResult();
                var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var cleanup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                fixture.State.CompletionGate = completion.Task;
                fixture.State.CleanupGate = cleanup.Task;
                var pending = fixture.Proxy.CompletedAsync(5);
                await fixture.State.AfterEntered.Task;
                Assert.That(pending.IsCompleted, Is.False);
                completion.SetResult();
                await fixture.State.CleanupEntered.Task;
                Assert.That(pending.IsCompleted, Is.False);
                cleanup.SetResult();
                Assert.That(await pending, Is.EqualTo(1234));
            }
        }

        /// <summary>
        /// Verifies the same scope resolves aspect dependencies and services requested during invocation
        /// </summary>
        [Test]
        public void Given_ScopedProvider_When_AspectRuns_Should_ExposeActualResolutionScope()
        {
            using (var services = new ServiceCollection().AddScoped<Behavior>().BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
            {
                using (var scope = services.CreateScope())
                {
                    var state = scope.ServiceProvider.GetRequiredService<Behavior>();
                    var configuration = new SimpleProxyConfiguration().AddGlobalAspect<TestAspect>();
                    IGeneratedAopService proxy = new LifecycleProxyAspect<GeneratedAopService>(new GeneratedAopService(), scope.ServiceProvider, configuration);
                    proxy.Echo(5);
                    Assert.That(state.Provider, Is.SameAs(scope.ServiceProvider));
                    ((IDisposable)proxy).Dispose();
                }
            }
        }

        /// <summary>
        /// Verifies deliberate parallel access to one asynchronous context retains every temporary value
        /// </summary>
        /// <returns>Completion after the operation and lifecycle assertions</returns>
        [Test]
        public async Task Given_ParallelHookWork_When_SharingOneContext_Should_KeepTemporaryDataThreadSafe()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var services = new ServiceCollection().BuildServiceProvider())
            {
                var configuration = new SimpleProxyConfiguration().AddGlobalAspect<ParallelStateAspect>(site => site.IsAsynchronous);
                var proxy = Proxy.Create<IGeneratedAopService>(new GeneratedAopService(), services, configuration);
                Assert.That(await proxy.InlineAsync(5), Is.EqualTo(5));
                ((IDisposable)proxy).Dispose();
            }
        }

        /// <summary>
        /// Verifies explicit recovery works after target suspension through every asynchronous return shape
        /// </summary>
        /// <param name="shape">Selected asynchronous return shape</param>
        /// <param name="awaitedAspect">Whether exception hooks also suspend</param>
        /// <returns>Completion after recovery and cleanup assertions</returns>
        [TestCase(AsyncReturnShape.Task, false)]
        [TestCase(AsyncReturnShape.Value, false)]
        [TestCase(AsyncReturnShape.VoidTask, false)]
        [TestCase(AsyncReturnShape.VoidValue, false)]
        [TestCase(AsyncReturnShape.Task, true)]
        [TestCase(AsyncReturnShape.Value, true)]
        [TestCase(AsyncReturnShape.VoidTask, true)]
        [TestCase(AsyncReturnShape.VoidValue, true)]
        public async Task Given_SuspendedFailure_When_ExplicitlyRecovered_Should_ReturnRecoveryAndCleanUp(AsyncReturnShape shape, bool awaitedAspect)
        {
            using (var fixture = new Fixture(awaitedAspect))
            {
                fixture.State.Recover = true;
                fixture.State.EntryGate.SetResult();
                var pending = InvokePending(fixture, shape);
                fixture.Target.Completion.SetException(fixture.Target.Failure);
                await pending;

                if (pending is Task<int> result)
                {
                    Assert.That(await result, Is.EqualTo(75));
                }

                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Verifies awaited translation retains its cause and cleanup failures retain both errors
        /// </summary>
        /// <param name="shape">Selected asynchronous return shape</param>
        /// <param name="failCleanup">Whether cleanup raises an additional failure</param>
        /// <returns>Completion after failure identity and cleanup assertions</returns>
        [TestCase(AsyncReturnShape.Task, false)]
        [TestCase(AsyncReturnShape.Value, false)]
        [TestCase(AsyncReturnShape.VoidTask, false)]
        [TestCase(AsyncReturnShape.VoidValue, false)]
        [TestCase(AsyncReturnShape.Task, true)]
        [TestCase(AsyncReturnShape.Value, true)]
        [TestCase(AsyncReturnShape.VoidTask, true)]
        [TestCase(AsyncReturnShape.VoidValue, true)]
        public async Task Given_AwaitedTranslation_When_CleanupCompletes_Should_PreserveEveryFailure(AsyncReturnShape shape, bool failCleanup)
        {
            using (var fixture = new Fixture(true))
            {
                fixture.State.Translate = true;
                fixture.State.FailCleanup = failCleanup;
                fixture.State.EntryGate.SetResult();
                var pending = InvokePending(fixture, shape);
                fixture.Target.Completion.SetException(fixture.Target.Failure);

                if (failCleanup)
                {
                    var aggregate = await Assert.ThrowsAsync<AggregateException>(async () => await pending);
                    var failures = aggregate!.Flatten().InnerExceptions;
                    Assert.That(failures.Count, Is.EqualTo(2));
                    Assert.That(failures[0].InnerException, Is.SameAs(fixture.Target.Failure));
                    Assert.That(failures[1].Message, Is.EqualTo("Cleanup failure"));
                }
                else
                {
                    var translated = await Assert.ThrowsAsync<ApplicationException>(async () => await pending);
                    Assert.That(translated!.InnerException, Is.SameAs(fixture.Target.Failure));
                }

                Assert.That(fixture.State.Events, Is.EqualTo(new[] { "before", "exception", "finally" }));
            }
        }

        /// <summary>
        /// Selects a controlled target operation without consuming value tasks repeatedly
        /// </summary>
        /// <param name="fixture">Isolated lifecycle scenario</param>
        /// <param name="shape">Selected asynchronous return shape</param>
        /// <returns>Task representing the complete generated lifecycle</returns>
        private static Task InvokePending(Fixture fixture, AsyncReturnShape shape)
        {
            return shape switch
            {
                AsyncReturnShape.Task => fixture.Proxy.PendingAsync(5),
                AsyncReturnShape.Value => fixture.Proxy.PendingValueAsync(5).AsTask(),
                AsyncReturnShape.VoidTask => fixture.Proxy.RunAsync(5),
                AsyncReturnShape.VoidValue => fixture.Proxy.RunValueAsync(5).AsTask(),
                _ => throw new ArgumentOutOfRangeException(nameof(shape))
            };
        }

        /// <summary>
        /// Owns a provider and generated proxy for one isolated lifecycle scenario
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private readonly ServiceProvider Services;

            /// <summary>
            /// Initializes an isolated proxy with synchronous or awaited test hooks
            /// </summary>
            /// <param name="asynchronous">Whether hooks suspend at the entry gate</param>
            public Fixture(bool asynchronous = false)
            {
                this.State = new Behavior();
                this.Target = new GeneratedAopService();
                this.Services = new ServiceCollection().AddSingleton(this.State).BuildServiceProvider();
                var configuration = new SimpleProxyConfiguration();

                if (asynchronous)
                {
                    configuration.AddGlobalAspect<AwaitedAspect>(site => site.IsAsynchronous);
                }
                else
                {
                    configuration.AddGlobalAspect<TestAspect>();
                }

                this.Proxy = new LifecycleProxyAspect<GeneratedAopService>(this.Target, this.Services, configuration);
            }

            /// <summary>
            /// Gets scenario controls and observations
            /// </summary>
            public Behavior State { get; }

            /// <summary>
            /// Gets the real target
            /// </summary>
            public GeneratedAopService Target { get; }

            /// <summary>
            /// Gets the generated proxy under test
            /// </summary>
            public IGeneratedAopService Proxy { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                ((IDisposable)this.Proxy).Dispose();
                this.Services.Dispose();
            }
        }

        /// <summary>
        /// Supplies scenario controls without storing invocation-local state on aspects
        /// </summary>
        private sealed class Behavior
        {
            public bool Mutate;
            public bool Bypass;
            public bool Recover;
            public bool Translate;
            public bool FailBefore;
            public bool FailCleanup;
            public IServiceProvider? Provider;
            public Task CompletionGate = Task.CompletedTask;
            public Task CleanupGate = Task.CompletedTask;
            public readonly ConcurrentQueue<string> Events = new ConcurrentQueue<string>();
            public readonly ConcurrentQueue<int> CleanupValues = new ConcurrentQueue<int>();
            public readonly ConcurrentBag<object> Contexts = new ConcurrentBag<object>();
            public readonly TaskCompletionSource EntryGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            public readonly TaskCompletionSource AfterEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            public readonly TaskCompletionSource CleanupEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        /// <summary>
        /// Exercises synchronous typed lifecycle controls through the public aspect API
        /// </summary>
        private sealed class TestAspect : MethodAspect
        {
            private readonly Behavior State;

            /// <summary>
            /// Initializes scenario-controlled hooks
            /// </summary>
            /// <param name="state">Scenario controls</param>
            public TestAspect(Behavior state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("before");
                this.State.Provider = invocation.GetServiceProvider();

                if (this.State.FailBefore)
                {
                    throw new ApplicationException("Entry failure");
                }

                if (this.State.Mutate)
                {
                    invocation.SetParameterValue(0, invocation.GetParameterValue<int>(0) + 1);
                }

                if (this.State.Bypass)
                {
                    invocation.Result = ArgumentValue.Cast<int, TResult>(90);
                    invocation.BypassInvocation();
                }
            }

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("after");

                if (this.State.Mutate && typeof(TResult) == typeof(int))
                {
                    invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) + 10);
                }
            }

            /// <inheritdoc/>
            public override void OnException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("exception");

                if (this.State.Recover)
                {
                    invocation.HandleException(typeof(TResult) == typeof(int) ? ArgumentValue.Cast<int, TResult>(75) : default!);
                }

                if (this.State.Translate)
                {
                    invocation.ReplaceException(new ApplicationException("Translated failure", invocation.Exception));
                }
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("finally");

                if (this.State.FailCleanup)
                {
                    throw new ApplicationException("Cleanup failure");
                }
            }
        }

        /// <summary>
        /// Exercises awaited hooks and retained isolated state after suspension
        /// </summary>
        private sealed class AwaitedAspect : AsyncMethodAspect
        {
            private readonly Behavior State;

            /// <summary>
            /// Initializes deterministic awaited hooks
            /// </summary>
            /// <param name="state">Scenario gates and observations</param>
            public AwaitedAspect(Behavior state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("before");
                this.State.Contexts.Add(invocation);
                invocation.SetTemporaryData("input", invocation.GetParameterValue<int>(0));
                await this.State.EntryGate.Task.ConfigureAwait(false);

                if (this.State.FailBefore)
                {
                    throw new ApplicationException("Entry failure");
                }

                if (this.State.Mutate)
                {
                    invocation.SetParameterValue(0, invocation.GetParameterValue<int>(0) + 1);
                }
            }

            /// <inheritdoc/>
            public override async ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("after");
                this.State.AfterEntered.TrySetResult();
                await this.State.CompletionGate.ConfigureAwait(false);

                if (this.State.Mutate)
                {
                    invocation.Result = ArgumentValue.Cast<int, TResult>(ArgumentValue.Cast<TResult, int>(invocation.Result) + 10);
                }

            }

            /// <inheritdoc/>
            public override async ValueTask OnExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("exception");
                await Task.Yield();

                if (this.State.Recover)
                {
                    invocation.HandleException(typeof(TResult) == typeof(int) ? ArgumentValue.Cast<int, TResult>(75) : default!);
                }

                if (this.State.Translate)
                {
                    invocation.ReplaceException(new ApplicationException("Translated failure", invocation.Exception));
                }
            }

            /// <inheritdoc/>
            public override async ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue("finally");
                this.State.CleanupEntered.TrySetResult();
                await this.State.CleanupGate.ConfigureAwait(false);
                this.State.CleanupValues.Enqueue((int)invocation.GetTemporaryData("input")!);

                if (this.State.FailCleanup)
                {
                    await Task.Yield();
                    throw new ApplicationException("Cleanup failure");
                }
            }
        }

        /// <summary>
        /// Reads cached method and parameter metadata using implementation precedence
        /// </summary>
        private sealed class MetadataAspect : MethodAspect
        {
            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                var method = (AopOffsetAttribute)invocation.GetOwningAttribute()!;
                var parameter = invocation.GetAttributeFromParameter<AopOffsetAttribute>(0);
                invocation.SetParameterValue(0, invocation.GetParameterValue<int>(0) + method.Offset + (parameter?.Offset ?? 0));
            }
        }

        /// <summary>
        /// Exercises synchronized temporary storage through one capturable asynchronous context
        /// </summary>
        private sealed class ParallelStateAspect : AsyncMethodAspect
        {
            /// <inheritdoc/>
            public override ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                Parallel.For(0, 128, index => invocation.SetTemporaryData(index.ToString(System.Globalization.CultureInfo.InvariantCulture), index));
                return ValueTask.CompletedTask;
            }

            /// <inheritdoc/>
            public override ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                for (var index = 0; index < 128; index++)
                {
                    Assert.That(invocation.GetTemporaryData(index.ToString(System.Globalization.CultureInfo.InvariantCulture)), Is.EqualTo(index));
                }

                return ValueTask.CompletedTask;
            }
        }

        /// <summary>
        /// Records nested lifecycle ordering for one aspect identity
        /// </summary>
        private abstract class OrderedAspect : MethodAspect
        {
            private readonly Behavior State;
            private readonly string Name;

            /// <summary>
            /// Initializes one ordered aspect identity
            /// </summary>
            /// <param name="state">Shared lifecycle observations</param>
            /// <param name="name">Aspect identity</param>
            protected OrderedAspect(Behavior state, string name)
            {
                this.State = state;
                this.Name = name;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue(this.Name + ".before");
            }

            /// <inheritdoc/>
            public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue(this.Name + ".after");
            }

            /// <inheritdoc/>
            public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Events.Enqueue(this.Name + ".finally");
            }
        }

        /// <summary>
        /// Records the outer ordered aspect
        /// </summary>
        private sealed class FirstAspect : OrderedAspect
        {
            /// <summary>
            /// Initializes outer ordering observations
            /// </summary>
            /// <param name="state">Shared lifecycle observations</param>
            public FirstAspect(Behavior state) : base(state, "first")
            {
            }
        }

        /// <summary>
        /// Records the inner ordered aspect
        /// </summary>
        private sealed class SecondAspect : OrderedAspect
        {
            /// <summary>
            /// Initializes inner ordering observations
            /// </summary>
            /// <param name="state">Shared lifecycle observations</param>
            public SecondAspect(Behavior state) : base(state, "second")
            {
            }
        }
    }
}
#pragma warning restore CA1861
