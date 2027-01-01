namespace SimpleProxy.Tests.DependencyInjection
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Provides a public runtime proxy target with observable lifetime behavior
    /// </summary>
    public sealed class TrackedService : ITrackedService, IDisposable
    {
        private readonly ScopeMarker Marker;
        private readonly Guid Id = Guid.NewGuid();

        /// <summary>
        /// Initializes a target with its container-owned dependency
        /// </summary>
        /// <param name="marker">Dependency identifying the target scope</param>
        /// <param name="calls">Target lifetime observations</param>
        public TrackedService(ScopeMarker marker, CallRecorder calls)
        {
            this.Marker = marker;
            calls.Targets.Add(this);
        }

        /// <summary>
        /// Gets the number of disposal calls received by the target
        /// </summary>
        public int DisposeCount { get; private set; }

        /// <inheritdoc/>
        public ScopeMarker GetMarker() => this.Marker;

        /// <inheritdoc/>
        public Guid GetId() => this.Id;

        /// <inheritdoc/>
        [Track("implementation")]
        public void ImplementationWins()
        {
        }

        /// <inheritdoc/>
        public async Task<int> GetValueAsync()
        {
            await Task.Yield();
            return 42;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            this.DisposeCount++;
        }
    }
}
