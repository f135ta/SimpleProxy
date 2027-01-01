namespace SimpleProxy.Tests.UnitOfWork
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Provides a generated interface proxy target for context interception tests
    /// </summary>
    public sealed class ContextService : IContextService
    {
        /// <inheritdoc/>
        public RecordingDbContext Save(RecordingDbContext context) => context;

        /// <inheritdoc/>
        public RecordingDbContext Read(RecordingDbContext context) => context;

        /// <inheritdoc/>
        public void Fail(RecordingDbContext context)
        {
            throw new InvalidOperationException("Target operation failed");
        }

        /// <inheritdoc/>
        public void MissingContext()
        {
            throw new InvalidOperationException("The target must not execute with missing context metadata");
        }

        /// <inheritdoc/>
        public Task<RecordingDbContext> SaveAsync(RecordingDbContext context, CancellationToken cancellationToken) => Task.FromResult(context);

        /// <inheritdoc/>
        public Task<RecordingDbContext> FailAsync(RecordingDbContext context) => Task.FromException<RecordingDbContext>(new InvalidOperationException("Asynchronous target failure"));
    }
}
