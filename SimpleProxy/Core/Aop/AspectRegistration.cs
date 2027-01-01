#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Stores one immutable attribute mapping or convention and its cached construction factory
    /// </summary>
    internal sealed class AspectRegistration
    {
        /// <summary>
        /// Initializes aspect selection and dependency activation
        /// </summary>
        /// <param name="attributeType">Attribute selecting this aspect or null for a convention</param>
        /// <param name="aspectType">Concrete aspect type</param>
        /// <param name="factory">Cached constructor factory</param>
        /// <param name="predicate">Optional convention predicate evaluated during proxy creation</param>
        /// <param name="order">Stable binding priority</param>
        internal AspectRegistration(Type? attributeType, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type aspectType, ObjectFactory factory, Func<MethodSite, bool>? predicate, int order)
        {
            this.AttributeType = attributeType;
            this.AspectType = aspectType;
            this.Factory = factory;
            this.Predicate = predicate;
            this.Order = order;
        }

        /// <summary>
        /// Gets the selecting annotation type or null for a convention
        /// </summary>
        internal Type? AttributeType { get; }

        /// <summary>
        /// Gets the concrete aspect type
        /// </summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        internal Type AspectType { get; }

        /// <summary>
        /// Gets the cached construction factory
        /// </summary>
        internal ObjectFactory Factory { get; }

        /// <summary>
        /// Gets the startup-time convention predicate
        /// </summary>
        internal Func<MethodSite, bool>? Predicate { get; }

        /// <summary>
        /// Gets the explicit binding priority
        /// </summary>
        internal int Order { get; }

        /// <summary>
        /// Gets or sets the shared aspect-type slot assigned once before configuration is frozen
        /// </summary>
        internal int InstanceSlot { get; set; }


    }
}
