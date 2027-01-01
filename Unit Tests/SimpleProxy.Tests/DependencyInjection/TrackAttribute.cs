namespace SimpleProxy.Tests.DependencyInjection
{
    using Attributes;

    /// <summary>
    /// Labels metadata used to select the test interceptor
    /// </summary>
    public sealed class TrackAttribute : MethodInterceptionAttribute
    {
        /// <summary>
        /// Initializes a labeled interception attribute
        /// </summary>
        /// <param name="name">Label identifying the attribute declaration</param>
        public TrackAttribute(string name)
        {
            this.Name = name;
        }

        /// <summary>
        /// Gets the declaration label
        /// </summary>
        public string Name { get; }

    }
}
