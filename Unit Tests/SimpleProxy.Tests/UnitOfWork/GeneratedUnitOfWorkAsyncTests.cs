namespace SimpleProxy.Tests.UnitOfWork
{
    using Extensions;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using NUnit.Framework;
    using SimpleProxy.UnitOfWork.Interfaces;
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using SimpleProxy.UnitOfWork;

    /// <summary>
    /// Verifies unit-of-work aspects await saving and keep context state isolated
    /// </summary>
    public sealed class GeneratedUnitOfWorkAsyncTests
    {
        /// <summary>
        /// Verifies a successful target cannot complete its caller until asynchronous saving finishes
        /// </summary>
        /// <returns>Completion after the save gate and assertions</returns>
        [Test]
        public async Task Given_SuspendedSave_When_TargetCompletes_Should_AwaitSaveBeforeReturning()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<RecordingDbContext>();
                    var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    context.SaveGate = gate.Task;
                    var pending = scope.ServiceProvider.GetRequiredService<IContextService>().SaveAsync(null, CancellationToken.None);
                    await context.SaveEntered.Task;
                    Assert.That(pending.IsCompleted, Is.False);
                    Assert.That(context.AsyncSaveCount, Is.Zero);
                    gate.SetResult();
                    Assert.That(await pending, Is.SameAs(context));
                    Assert.That(context.AsyncSaveCount, Is.EqualTo(1));
                    Assert.That(context.SaveCount, Is.Zero);
                    Assert.That(context.DisposeCount, Is.Zero);
                }
            }
        }

        /// <summary>
        /// Verifies cancellation reaches asynchronous saving without converting failure into success
        /// </summary>
        /// <returns>Completion after observing the canceled save</returns>
        [Test]
        public async Task Given_SaveCancellation_When_SavePending_Should_PreserveTokenAndContextOwnership()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    using (var cancellation = new CancellationTokenSource())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<RecordingDbContext>();
                        context.SaveGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously).Task;

                        var pending = scope.ServiceProvider.GetRequiredService<IContextService>().SaveAsync(null, cancellation.Token);
                        await context.SaveEntered.Task;

                        // Cancellation must run inline before the test observes the pending operation
                        // ReSharper disable once MethodHasAsyncOverload
                        cancellation.Cancel();
                        try
                        {
                            await pending;
                            Assert.Fail("Canceled save returned success");
                        }
                        catch (OperationCanceledException failure)
                        {
                            Assert.That(failure.CancellationToken, Is.EqualTo(cancellation.Token));
                        }

                        Assert.That(pending.IsCanceled, Is.True);
                        Assert.That(context.LastSaveToken, Is.EqualTo(cancellation.Token));
                        Assert.That(context.AsyncSaveCount, Is.Zero);
                        Assert.That(context.DisposeCount, Is.Zero);
                    }
                }
            }
        }

        /// <summary>
        /// Verifies reused aspects cannot mix caller-supplied contexts across concurrent calls
        /// </summary>
        /// <returns>Completion after both independent save gates</returns>
        [Test]
        public async Task Given_ConcurrentCallsWithSeparateContexts_When_Saved_Should_RetainEachInvocationContext()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
                // ReSharper disable once UseAwaitUsing
                {
                    using (var first = CreateContext())
                    // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
                    // ReSharper disable once UseAwaitUsing
                    {
                        using (var second = CreateContext())
                        {
                            var firstGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                            var secondGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                            first.SaveGate = firstGate.Task;
                            second.SaveGate = secondGate.Task;

                            var service = scope.ServiceProvider.GetRequiredService<IContextService>();
                            var firstPending = service.SaveAsync(first, CancellationToken.None);
                            var secondPending = service.SaveAsync(second, CancellationToken.None);

                            await Task.WhenAll(first.SaveEntered.Task, second.SaveEntered.Task);

                            firstGate.SetResult();
                            Assert.That(await firstPending, Is.SameAs(first));
                            Assert.That(secondPending.IsCompleted, Is.False);

                            secondGate.SetResult();
                            Assert.That(await secondPending, Is.SameAs(second));
                            Assert.That(first.AsyncSaveCount, Is.EqualTo(1));
                            Assert.That(second.AsyncSaveCount, Is.EqualTo(1));
                            Assert.That(first.DisposeCount, Is.Zero);
                            Assert.That(second.DisposeCount, Is.Zero);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Verifies failed asynchronous target operations never start saving
        /// </summary>
        /// <returns>Completion after target failure assertions</returns>
        [Test]
        public async Task Given_AsyncTargetFailure_When_Called_Should_PropagateWithoutSaving()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<RecordingDbContext>();
                    try
                    {
                        await scope.ServiceProvider.GetRequiredService<IContextService>().FailAsync(null);
                        Assert.Fail("Failed target returned success");
                    }
                    catch (InvalidOperationException failure)
                    {
                        Assert.That(failure.Message, Is.EqualTo("Asynchronous target failure"));
                    }

                    Assert.That(context.SaveEntered.Task.IsCompleted, Is.False);
                    Assert.That(context.AsyncSaveCount, Is.Zero);
                    Assert.That(context.SaveCount, Is.Zero);
                }
            }
        }

        /// <summary>
        /// Verifies failed saving faults the operation even when its target already succeeded
        /// </summary>
        /// <returns>Completion after observing the original save failure</returns>
        [Test]
        public async Task Given_SaveFailure_When_TargetSucceeded_Should_FaultCallerWithOriginalFailure()
        {
            // Synchronous disposal is intentional here and keeps coverage of the IDisposable ownership path
            // ReSharper disable once UseAwaitUsing
            using (var provider = CreateServices().BuildServiceProvider())
            {
                using (var scope = provider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<RecordingDbContext>();
                    var failure = new InvalidOperationException("Controlled save failure");
                    context.SaveFailure = failure;
                    try
                    {
                        await scope.ServiceProvider.GetRequiredService<IContextService>().SaveAsync(null, CancellationToken.None);
                        Assert.Fail("Failed save returned success");
                    }
                    catch (InvalidOperationException observed)
                    {
                        Assert.That(observed, Is.SameAs(failure));
                    }

                    Assert.That(context.AsyncSaveCount, Is.Zero);
                    Assert.That(context.DisposeCount, Is.Zero);
                }
            }
        }

        /// <summary>
        /// Configures one test database and generated scoped context service
        /// </summary>
        /// <returns>Isolated service registrations</returns>
        private static ServiceCollection CreateServices()
        {
            var services = new ServiceCollection();
            services.AddDbContext<RecordingDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.EnableSimpleProxy(configuration => configuration.AddInterceptor<UnitOfWorkAttribute, UnitOfWorkInterceptor>());
            services.AddScopedWithProxy<IContextService, ContextService>();
            return services;
        }

        /// <summary>
        /// Creates a caller-owned context for independent concurrent operation state
        /// </summary>
        /// <returns>New context owned by the test</returns>
        private static RecordingDbContext CreateContext() => new RecordingDbContext(new DbContextOptionsBuilder<RecordingDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    }
}
