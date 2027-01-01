namespace SimpleProxy.Tests.Aop
{
    using System;

    /// <summary>
    /// Supplies test metadata for method selection and parameter contracts
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Parameter)]
    public sealed class AopOffsetAttribute : Attribute
    {
        /// <summary>
        /// Initializes the metadata offset
        /// </summary>
        /// <param name="offset">Amount added to the argument</param>
        public AopOffsetAttribute(int offset)
        {
            this.Offset = offset;
        }

        /// <summary>
        /// Gets the supplied offset
        /// </summary>
        public int Offset { get; }

    }
}
