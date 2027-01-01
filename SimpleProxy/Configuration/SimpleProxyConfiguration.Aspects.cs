#nullable enable
namespace SimpleProxy.Configuration
{
    using Core.Aop;
    using Core.Contracts;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Reflection;
    using System.Threading;

    /// <summary>
    /// Configures generated aspect selection and freezes it before invocation plans are bound
    /// </summary>
    public sealed partial class SimpleProxyConfiguration
    {
        private readonly Lock AspectLock = new Lock();
        private readonly List<AspectRegistration> AspectMappings = new List<AspectRegistration>();
        private readonly ConcurrentDictionary<(MethodInfo Method, Type Target), MethodSite> AspectSites = new ConcurrentDictionary<(MethodInfo Method, Type Target), MethodSite>();
        private readonly ConcurrentDictionary<(MethodInfo[] Methods, Type Target), ProxyPlan> ProxyPlans = new ConcurrentDictionary<(MethodInfo[] Methods, Type Target), ProxyPlan>();
        private AspectRegistration[]? FrozenAspects;
        private AspectOrder CompletionOrder = AspectOrder.Nested;
        private bool CanCacheAspectPlans;

        /// <summary>
        /// Maps an annotation to a reusable dependency-injected aspect
        /// </summary>
        /// <typeparam name="TAttribute">Annotation selecting the aspect</typeparam>
        /// <typeparam name="TAspect">Aspect implementation</typeparam>
        /// <param name="order">Priority before stable annotation discovery order</param>
        /// <returns>The current configuration for fluent setup</returns>
        public SimpleProxyConfiguration AddAspect<TAttribute, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TAspect>(int order = 0) where TAttribute : Attribute where TAspect : MethodAspect
        {
            lock (this.AspectLock)
            {
                this.ThrowIfAspectConfigurationFrozen();

                if (this.AspectMappings.Exists(mapping => mapping.AttributeType == typeof(TAttribute)))
                {
                    throw new InvalidOperationException("An aspect is already mapped to this annotation type");
                }

                this.AspectMappings.Add(new AspectRegistration(typeof(TAttribute), typeof(TAspect), ActivatorUtilities.CreateFactory(typeof(TAspect), Type.EmptyTypes), null, order));
            }

            return this;
        }

        /// <summary>
        /// Applies an aspect by convention without requiring operation annotations
        /// </summary>
        /// <typeparam name="TAspect">Aspect implementation</typeparam>
        /// <param name="predicate">Startup-time operation selection predicate or null for all operations</param>
        /// <param name="order">Priority before stable registration order</param>
        /// <returns>The current configuration for fluent setup</returns>
        public SimpleProxyConfiguration AddGlobalAspect<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TAspect>(Func<MethodSite, bool>? predicate = null, int order = 0) where TAspect : MethodAspect
        {
            lock (this.AspectLock)
            {
                this.ThrowIfAspectConfigurationFrozen();
                this.AspectMappings.Add(new AspectRegistration(null, typeof(TAspect), ActivatorUtilities.CreateFactory(typeof(TAspect), Type.EmptyTypes), predicate, order));
            }

            return this;
        }

        /// <summary>
        /// Selects successful completion ordering for generated aspect calls
        /// </summary>
        /// <param name="order">Nested or sequential completion ordering</param>
        /// <returns>The current configuration for fluent setup</returns>
        public SimpleProxyConfiguration WithAspectOrder(AspectOrder order)
        {
            lock (this.AspectLock)
            {
                this.ThrowIfAspectConfigurationFrozen();

                if (!Enum.IsDefined(order))
                {
                    throw new ArgumentOutOfRangeException(nameof(order));
                }

                this.CompletionOrder = order;
            }

            return this;
        }

        /// <summary>
        /// Freezes mappings and returns a stable array shared by all subsequent bindings
        /// </summary>
        /// <returns>Immutable registration snapshot</returns>
        internal AspectRegistration[] FreezeAspects()
        {
            lock (this.AspectLock)
            {
                if (this.FrozenAspects != null)
                {
                    return this.FrozenAspects;
                }

                var slots = new Dictionary<Type, int>();
                foreach (var mapping in this.AspectMappings)
                {
                    if (!slots.TryGetValue(mapping.AspectType, out var slot))
                    {
                        slot = slots.Count;
                        slots.Add(mapping.AspectType, slot);
                    }

                    mapping.InstanceSlot = slot;
                }

                this.CanCacheAspectPlans = true;
                foreach (var mapping in this.AspectMappings)
                {
                    if (mapping.Predicate != null && mapping.Predicate != ParameterContractAspect.AppliesTo)
                    {
                        this.CanCacheAspectPlans = false;
                    }
                }

                this.FrozenAspects = this.AspectMappings.ToArray();
                return this.FrozenAspects;
            }
        }

        /// <summary>
        /// Gets cached operation metadata without retaining a dependency resolution scope
        /// </summary>
        /// <param name="method">Contract method definition</param>
        /// <param name="targetType">Concrete target type</param>
        /// <param name="metadataResolver">Compiler-selected target metadata resolver</param>
        /// <returns>Cached immutable operation metadata</returns>
        private MethodSite GetAspectSite(MethodInfo method, Type targetType, Func<MethodInfo, Type, MethodInfo?>? metadataResolver)
        {
            return this.AspectSites.GetOrAdd((method, targetType), static (key, resolver) => new MethodSite(key.Method, key.Target, resolver), metadataResolver);
        }

        /// <summary>
        /// Shares complete contract layouts while resolving each proxy's actual aspect instances
        /// </summary>
        /// <param name="methods">Stable generated array of contract operations</param>
        /// <param name="targetType">Concrete target type</param>
        /// <param name="metadataResolver">Compiler-selected target metadata resolver</param>
        /// <param name="scope">Proxy-local activation state</param>
        /// <returns>Shared plan array or an independent dynamic selection</returns>
        internal AspectPlan[] GetProxyPlans(MethodInfo[] methods, Type targetType, AspectScope scope, Func<MethodInfo, Type, MethodInfo?>? metadataResolver)
        {
            var registrations = this.FreezeAspects();

            if (!this.CanCacheAspectPlans)
            {
                return this.CreateDynamicPlans(methods, targetType, registrations, scope, metadataResolver);
            }

            var plan = this.ProxyPlans.GetOrAdd((methods, targetType), static (key, state) => state.Configuration.CreateProxyPlan(key.Methods, key.Target, state.Registrations, state.MetadataResolver), (Configuration: this, Registrations: registrations, MetadataResolver: metadataResolver));
            return plan.Bind(scope);
        }

        /// <summary>
        /// Preserves operation-by-operation predicate evaluation and validation for arbitrary conventions
        /// </summary>
        /// <param name="methods">Contract operations in generated dispatch order</param>
        /// <param name="targetType">Concrete target type</param>
        /// <param name="metadataResolver">Compiler-selected target metadata resolver</param>
        /// <param name="registrations">Frozen selection policies</param>
        /// <param name="scope">Proxy-local activation state</param>
        /// <returns>Independent plans retaining the original selection/validation order</returns>
        private AspectPlan[] CreateDynamicPlans(MethodInfo[] methods, Type targetType, AspectRegistration[] registrations, AspectScope scope, Func<MethodInfo, Type, MethodInfo?>? metadataResolver)
        {
            var slots = new Dictionary<int, int>();
            var plans = new AspectPlan[methods.Length];
            for (var index = 0; index < methods.Length; index++)
            {
                var site = this.GetAspectSite(methods[index], targetType, metadataResolver);
                var bindings = CreateBindings(site, registrations, slots);
                scope.ReserveSlots(slots.Count);
                plans[index] = AspectPlan.CreateBound(site, bindings, this.CompletionOrder, scope, slots.Count);
            }

            return plans;
        }

        /// <summary>
        /// Assigns dense activation slots only to aspects selected by this generated contract
        /// </summary>
        /// <param name="methods">Contract operations in generated dispatch order</param>
        /// <param name="targetType">Concrete target type</param>
        /// <param name="metadataResolver">Compiler-selected target metadata resolver</param>
        /// <param name="registrations">Frozen aspect selection policies</param>
        /// <returns>Immutable layout with no service provider or proxy references</returns>
        private ProxyPlan CreateProxyPlan(MethodInfo[] methods, Type targetType, AspectRegistration[] registrations, Func<MethodInfo, Type, MethodInfo?>? metadataResolver)
        {
            var slots = new Dictionary<int, int>();
            var plans = new AspectPlan[methods.Length];
            for (var index = 0; index < methods.Length; index++)
            {
                var site = this.GetAspectSite(methods[index], targetType, metadataResolver);
                plans[index] = new AspectPlan(site, CreateBindings(site, registrations, slots), this.CompletionOrder);
            }

            return new ProxyPlan(plans, slots.Count);
        }

        /// <summary>
        /// Selects and orders registrations without capturing proxy instances or service providers
        /// </summary>
        /// <param name="site">Cached operation and implementation annotations</param>
        /// <param name="registrations">Frozen registration snapshot</param>
        /// <param name="slots">Dense activation slots shared across the selected contract</param>
        /// <returns>Selected immutable bindings</returns>
        private static AspectBinding[] CreateBindings(MethodSite site, AspectRegistration[] registrations, Dictionary<int, int> slots)
        {
            AspectBinding? single = null;
            List<AspectBinding>? bindings = null;

            // ReSharper disable once ForCanBeConvertedToForeach
            for (var index = 0; index < site.Attributes.Count; index++)
            {
                var attribute = site.Attributes[index];
                var attributeType = attribute.GetType();
                AspectRegistration? registration = null;

                // ReSharper disable once ForCanBeConvertedToForeach
                // ReSharper disable once LoopCanBeConvertedToQuery
                for (var candidate = 0; candidate < registrations.Length; candidate++)
                {
                    // ReSharper disable once InvertIf
                    if (registrations[candidate].AttributeType == attributeType)
                    {
                        registration = registrations[candidate];
                        break;
                    }
                }

                if (registration != null)
                {
                    AddBinding(ref single, ref bindings, registration, attribute, slots);
                }
                else if (attribute is Attributes.MethodInterceptionAttribute)
                {
                    throw new InvalidOperationException($"No aspect is registered for {attribute.GetType().FullName}; register it with AddAspect or AddInterceptor before creating the proxy");
                }
            }

            foreach (var registration in registrations)
            {
                if (registration.AttributeType == null && (registration.Predicate == null || registration.Predicate(site)))
                {
                    AddBinding(ref single, ref bindings, registration, null, slots);
                }
            }

            if (bindings == null)
            {
                var values = single.HasValue ? new[] { single.Value } : Array.Empty<AspectBinding>();
                return values;
            }

            if (bindings.Count > 1)
            {
                bindings.Sort(CompareBindings);
            }

            return bindings.ToArray();
        }

        /// <summary>
        /// Stores the common single-aspect case without allocating a temporary list
        /// </summary>
        /// <param name="single">First discovered binding</param>
        /// <param name="bindings">Multiple-binding storage allocated only when necessary</param>
        /// <param name="registration">Immutable aspect activation registration</param>
        /// <param name="attribute">Selecting annotation or null for a convention</param>
        /// <param name="slots">Dense contract-local activation slot assignments</param>
        private static void AddBinding(ref AspectBinding? single, ref List<AspectBinding>? bindings, AspectRegistration registration, Attribute? attribute, Dictionary<int, int> slots)
        {
            if (!slots.TryGetValue(registration.InstanceSlot, out var slot))
            {
                slot = slots.Count;
                slots.Add(registration.InstanceSlot, slot);
            }

            if (bindings != null)
            {
                bindings.Add(new AspectBinding(registration, attribute, slot, bindings.Count));
                return;
            }

            if (single.HasValue)
            {
                bindings = new List<AspectBinding>(4)
                {
                    single.Value,
                    new AspectBinding(registration, attribute, slot, 1)
                };
                return;
            }

            single = new AspectBinding(registration, attribute, slot, 0);
        }

        /// <summary>
        /// Preserves explicit priority and stable discovery order without sorting iterators
        /// </summary>
        /// <param name="left">First binding</param>
        /// <param name="right">Second binding</param>
        /// <returns>Relative binding order</returns>
        private static int CompareBindings(AspectBinding left, AspectBinding right)
        {
            var priority = left.Registration.Order.CompareTo(right.Registration.Order);
            return priority != 0 ? priority : left.Position.CompareTo(right.Position);
        }

        /// <summary>
        /// Rejects configuration mutation after generated proxies start using it
        /// </summary>
        private void ThrowIfAspectConfigurationFrozen()
        {
            if (this.FrozenAspects != null)
            {
                throw new InvalidOperationException("Aspect configuration cannot change after proxy creation");
            }
        }
    }
}
