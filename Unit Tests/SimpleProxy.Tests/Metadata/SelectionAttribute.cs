namespace SimpleProxy.Tests.Metadata
{
    using System;
    using Attributes;

    /// <summary>
    /// Identifies repeated method, property and event selections for metadata regressions
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Event, AllowMultiple = true)]
    public sealed class SelectionAttribute : MethodInterceptionAttribute
    {
        /// <summary>
        /// Initializes the selected annotation identity
        /// </summary>
        /// <param name="name">Annotation identity</param>
        public SelectionAttribute(string name)
        {
            this.Name = name;
        }

        /// <summary>
        /// Gets the annotation identity
        /// </summary>
        public string Name { get; }

    }
}
