namespace SimpleProxy.Tests.UnitOfWork
{
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Records save and disposal calls made through the unit-of-work interceptor
    /// </summary>
    public sealed class RecordingDbContext : DbContext
    {
        /// <summary>
        /// Initializes the test context with its registered provider options
        /// </summary>
        /// <param name="options">Options owned by the test service registration</param>
        public RecordingDbContext(DbContextOptions<RecordingDbContext> options) : base(options)
        {
        }

        /// <summary>
        /// Gets the number of successful save requests
        /// </summary>
        public int SaveCount { get; private set; }

        /// <summary>
        /// Gets the number of disposal requests
        /// </summary>
        public int DisposeCount { get; private set; }


        /// <summary>
        /// Gets completed asynchronous save requests
        /// </summary>
        public int AsyncSaveCount { get; private set; }

        /// <summary>
        /// Gets the cancellation token propagated to asynchronous saving
        /// </summary>
        public CancellationToken LastSaveToken { get; private set; }

        /// <summary>
        /// Gets or sets the gate controlling asynchronous save completion
        /// </summary>
        public Task SaveGate { get; set; } = Task.CompletedTask;

        /// <summary>
        /// Gets or sets a controlled save failure
        /// </summary>
        public Exception SaveFailure { get; set; }

        /// <summary>
        /// Gets notification that asynchronous saving has started
        /// </summary>
        public TaskCompletionSource SaveEntered { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc/>
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            this.LastSaveToken = cancellationToken;
            this.SaveEntered.TrySetResult();
            await this.SaveGate.WaitAsync(cancellationToken).ConfigureAwait(false);

            if (this.SaveFailure != null)
            {
                throw this.SaveFailure;
            }

            var result = await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            this.AsyncSaveCount++;
            return result;
        }

        /// <inheritdoc/>
        public override int SaveChanges()
        {
            var result = base.SaveChanges();
            this.SaveCount++;
            return result;
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.DisposeCount++;
            base.Dispose();
        }
    }
}
