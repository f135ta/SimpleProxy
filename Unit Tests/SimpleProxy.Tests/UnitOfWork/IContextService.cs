namespace SimpleProxy.Tests.UnitOfWork
{
    using SimpleProxy.UnitOfWork;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Exercises context injection and optional saving through a public proxy contract
    /// </summary>
    public interface IContextService
    {
        /// <summary>
        /// Receives a context and saves after successful completion
        /// </summary>
        /// <param name="context">Optional caller-owned context</param>
        /// <returns>Context received by the target</returns>
        [UnitOfWork(typeof(RecordingDbContext), SaveChanges = true)]
        RecordingDbContext Save(RecordingDbContext context);

        /// <summary>
        /// Receives a context without automatically saving
        /// </summary>
        /// <param name="context">Optional caller-owned context</param>
        /// <returns>Context received by the target</returns>
        [UnitOfWork(typeof(RecordingDbContext))]
        RecordingDbContext Read(RecordingDbContext context);

        /// <summary>
        /// Fails before the after-invocation save callback
        /// </summary>
        /// <param name="context">Optional caller-owned context</param>
        [UnitOfWork(typeof(RecordingDbContext), SaveChanges = true)]
        void Fail(RecordingDbContext context);

        /// <summary>
        /// Exercises validation of a missing context parameter
        /// </summary>
#pragma warning disable SP1004 // Deliberately malformed contract verifies the runtime guard too
        [UnitOfWork(typeof(RecordingDbContext))]
        void MissingContext();
#pragma warning restore SP1004

        /// <summary>
        /// Saves the registered or supplied context asynchronously after target completion
        /// </summary>
        /// <param name="context">Optional caller-owned context</param>
        /// <param name="cancellationToken">Save cancellation token</param>
        /// <returns>Context supplied to the target</returns>
        [UnitOfWork(typeof(RecordingDbContext), SaveChanges = true)]
        Task<RecordingDbContext> SaveAsync(RecordingDbContext context, CancellationToken cancellationToken);

        /// <summary>
        /// Returns a failed target operation without saving
        /// </summary>
        /// <param name="context">Optional caller-owned context</param>
        /// <returns>Failed target task</returns>
        [UnitOfWork(typeof(RecordingDbContext), SaveChanges = true)]
        Task<RecordingDbContext> FailAsync(RecordingDbContext context);
    }
}
