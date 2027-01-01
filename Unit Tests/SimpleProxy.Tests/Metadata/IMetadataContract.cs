namespace SimpleProxy.Tests.Metadata
{
    using System;

    /// <summary>
    /// Exercises associated-member and repeated interception annotations
    /// </summary>
    internal interface IMetadataContract
    {
        /// <summary>
        /// Gets or sets a property whose implementation overrides contract selections
        /// </summary>
        [Selection("contract.property")]
        int Value { get; set; }

        /// <summary>
        /// Gets or sets an implementation-inherited annotated property
        /// </summary>
        [Selection("contract.inherited")]
        int Inherited { get; set; }

        /// <summary>
        /// Reports annotated event subscription boundaries
        /// </summary>
        [Selection("contract.event")]
        event Action Changed;

        /// <summary>
        /// Preserves multiple annotations of one type
        /// </summary>
        /// <returns>Constant target result</returns>
        [Selection("contract.one")]
        [Selection("contract.two")]
        int Repeated();
    }
}
