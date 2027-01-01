#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System.Threading;

    /// <summary>
    /// Shares operation arrays and compact activation layouts across compatible proxies
    /// </summary>
    internal sealed class ProxyPlan
    {
        private readonly AspectPlan[] Templates;
        private readonly int SlotCount;
        private AspectPlan[]? CommonPlans;

        /// <summary>
        /// Initializes an immutable generated-contract layout
        /// </summary>
        /// <param name="templates">Operation templates in generated dispatch order</param>
        /// <param name="slotCount">Distinct aspects selected across the contract</param>
        internal ProxyPlan(AspectPlan[] templates, int slotCount)
        {
            this.Templates = templates;
            this.SlotCount = slotCount;
        }

        /// <summary>
        /// Validates actual scoped aspects and reuses the common capability array when compatible
        /// </summary>
        /// <param name="scope">Independent proxy-local activation state</param>
        /// <returns>Operation plans without proxy or service-provider references</returns>
        internal AspectPlan[] Bind(AspectScope scope)
        {
            var cached = Volatile.Read(ref this.CommonPlans);
            var common = cached ?? this.Templates;
            AspectPlan[]? selected = null;
            for (var index = 0; index < this.Templates.Length; index++)
            {
                var plan = this.Templates[index].Bind(scope, this.SlotCount);

                if (selected == null && !ReferenceEquals(plan, common[index]))
                {
                    selected = (AspectPlan[])common.Clone();
                }

                if (selected != null)
                {
                    selected[index] = plan;
                }
            }

            if (cached == null)
            {
                Interlocked.CompareExchange(ref this.CommonPlans, selected ?? common, null);
            }

            return selected ?? common;
        }
    }
}
