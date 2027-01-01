#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;

    /// <summary>
    /// Binds an immutable aspect registration to its immutable selecting annotation
    /// </summary>
    internal readonly struct AspectBinding
    {
        /// <summary>
        /// Initializes a shared aspect binding
        /// </summary>
        /// <param name="registration">Immutable activation registration</param>
        /// <param name="attribute">Selecting annotation or null for a convention</param>
        /// <param name="slot">Compact contract-local activation slot</param>
        /// <param name="position">Stable discovery position used to break priority ties</param>
        internal AspectBinding(AspectRegistration registration, Attribute? attribute, int slot, int position)
        {
            this.Registration = registration;
            this.Attribute = attribute;
            this.InstanceSlot = slot;
            this.Position = position;
        }

        /// <summary>
        /// Gets the immutable activation registration
        /// </summary>
        internal AspectRegistration Registration { get; }

        /// <summary>
        /// Gets its immutable annotation
        /// </summary>
        internal Attribute? Attribute { get; }

        /// <summary>
        /// Gets the compact contract-local activation slot
        /// </summary>
        internal int InstanceSlot { get; }

        /// <summary>
        /// Gets the discovery tie-breaker
        /// </summary>
        internal int Position { get; }

    }
}
