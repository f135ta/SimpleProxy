namespace SimpleProxy.Tests.DependencyInjection
{
    using System.Collections.Generic;
    /// <summary>
    /// Records interceptor outcomes for registration tests
    /// </summary>
    public sealed class CallRecorder
    {
        /// <summary>
        /// Gets created targets for disposal observations
        /// </summary>
        public List<TrackedService> Targets { get; } = new List<TrackedService>();

        /// <summary>
        /// Gets or sets the number of before callbacks
        /// </summary>
        public int Before { get; set; }

        /// <summary>
        /// Gets or sets the number of after callbacks
        /// </summary>
        public int After { get; set; }

        /// <summary>
        /// Gets or sets the dependency resolved by the interceptor
        /// </summary>
        public ScopeMarker Marker { get; set; }

        /// <summary>
        /// Gets or sets the selected attribute label
        /// </summary>
        public string AttributeName { get; set; }

    }
}
