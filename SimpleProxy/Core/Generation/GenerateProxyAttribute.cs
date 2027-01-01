namespace SimpleProxy.Core.Generation
{
    using System;

    /// <summary>
    /// Registers an explicit source-generation root for interfaces used through indirect generic factories
    /// </summary>
    [AttributeUsage(AttributeTargets.Interface)]
    public sealed class GenerateProxyAttribute : Attribute
    {
        /// <summary>
        /// Initializes a stable generated type prefix
        /// </summary>
        /// <param name="name">Generated implementation prefix</param>
        public GenerateProxyAttribute(string name)
        {
            this.Name = name;
        }

        /// <summary>
        /// Gets the generated implementation prefix
        /// </summary>
        // The generator reads constructor metadata while consumers may read this public attribute property
        // ReSharper disable once UnusedAutoPropertyAccessor.Global
        public string Name { get; }

    }
}
