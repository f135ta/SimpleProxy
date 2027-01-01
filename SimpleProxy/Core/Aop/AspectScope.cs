#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Configuration;
    using Interfaces;
    using System;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Owns bound aspect instances and the resolution provider for one generated proxy
    /// </summary>
    public class AspectScope
    {
        private MethodAspect? FirstInstance;
        private MethodAspect?[]? AdditionalInstances;
        private AspectPlan[] Plans = Array.Empty<AspectPlan>();
        private readonly IProxyOwnership? Ownership;
        private int Disposed;

        /// <summary>
        /// Initializes proxy-local bindings without capturing another dependency provider
        /// </summary>
        /// <param name="services">Provider resolving proxy dependencies</param>
        /// <param name="ownership">Optional target ownership shared with the creating container</param>
        protected AspectScope(IServiceProvider services, IProxyOwnership? ownership)
        {
            ArgumentNullException.ThrowIfNull(services);
            this.Services = services;
            this.Ownership = ownership;
        }

        /// <summary>
        /// Gets the provider from the actual proxy resolution scope
        /// </summary>
        internal IServiceProvider Services { get; }

        /// <summary>
        /// Reads immutable operation metadata shared by compatible proxy instances
        /// </summary>
        /// <param name="operation">Generated operation index</param>
        /// <returns>Operation plan matching this proxy's actual aspect capabilities</returns>
        protected internal AspectPlan GetPlan(int operation) => this.Plans[operation];

        /// <summary>
        /// Reads an aspect already initialized during generated construction
        /// </summary>
        /// <param name="slot">Compact contract-local activation slot</param>
        /// <returns>Proxy-local aspect instance</returns>
        internal MethodAspect GetAspect(int slot) => slot == 0 ? this.FirstInstance! : this.AdditionalInstances![slot - 1]!;

        /// <summary>
        /// Rejects calls through an already disposed proxy
        /// </summary>
        protected void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref this.Disposed) != 0, this);
        }

        /// <summary>
        /// Releases an owned target once without making non-resource wrappers container-tracked disposables
        /// </summary>
        protected void Dispose()
        {
            if (Volatile.Read(ref this.Disposed) != 0)
            {
                return;
            }

            if (this.Ownership != null && !this.Ownership.CanDisposeSynchronously)
            {
                throw new InvalidOperationException("This proxy requires asynchronous disposal; use DisposeAsync");
            }

            if (Interlocked.Exchange(ref this.Disposed, 1) == 0)
            {
                this.Ownership?.Dispose();
            }
        }

        /// <summary>
        /// Releases an owned target asynchronously once
        /// </summary>
        /// <returns>Completion after owned target cleanup</returns>
        protected ValueTask DisposeAsync()
        {
            return Interlocked.Exchange(ref this.Disposed, 1) == 0 && this.Ownership != null ? this.Ownership.DisposeAsync() : ValueTask.CompletedTask;
        }

        /// <summary>
        /// Initializes shared operation plans and compact proxy-local activation slots
        /// </summary>
        /// <param name="methods">Generated contract operations in dispatch order</param>
        /// <param name="targetType">Concrete target type</param>
        /// <param name="configuration">Frozen operation selection configuration</param>
        /// <param name="metadataResolver">Generated implementation metadata without runtime interface maps</param>
        protected void Initialize(MethodInfo[] methods, Type targetType, SimpleProxyConfiguration configuration, Func<MethodInfo, Type, MethodInfo?>? metadataResolver = null)
        {
            this.Plans = configuration.GetProxyPlans(methods, targetType, this, metadataResolver);
        }

        /// <summary>
        /// Reserves newly discovered slots without reevaluating later stateful selections early
        /// </summary>
        /// <param name="slotCount">Dense activation slots discovered so far</param>
        internal void ReserveSlots(int slotCount)
        {
            if (slotCount <= 1)
            {
                return;
            }

            if (this.AdditionalInstances == null)
            {
                this.AdditionalInstances = new MethodAspect?[slotCount - 1];
            }
            else if (this.AdditionalInstances.Length < slotCount - 1)
            {
                Array.Resize(ref this.AdditionalInstances, slotCount - 1);
            }
        }

        /// <summary>
        /// Resolves dependencies once per proxy and reuses stateless aspect instances across its methods
        /// </summary>
        /// <param name="registration">Configured aspect activation policy</param>
        /// <param name="slot">Compact contract-local activation slot</param>
        /// <param name="slotCount">Number of aspects selected across this contract</param>
        /// <returns>Reusable aspect whose invocation state remains in value contexts</returns>
        internal MethodAspect Resolve(AspectRegistration registration, int slot, int slotCount)
        {
            if (slot == 0 && this.FirstInstance != null)
            {
                return this.FirstInstance!;
            }

            if (slot != 0 && this.AdditionalInstances != null && this.AdditionalInstances[slot - 1] is { } existing)
            {
                return existing;
            }

            var resolved = this.Services.GetService(registration.AspectType) as MethodAspect;

            if (resolved == null)
            {
                if (typeof(IDisposable).IsAssignableFrom(registration.AspectType) || typeof(IAsyncDisposable).IsAssignableFrom(registration.AspectType))
                {
                    throw new InvalidOperationException("Disposable aspects must be registered with the service provider so their lifetime is tracked");
                }

                resolved = (MethodAspect)registration.Factory(this.Services, Array.Empty<object>());
            }

            if (slot == 0)
            {
                this.FirstInstance = resolved;
            }
            else
            {
                this.AdditionalInstances ??= new MethodAspect?[slotCount - 1];
                this.AdditionalInstances[slot - 1] = resolved;
            }

            return resolved;
        }

    }
}
