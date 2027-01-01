#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;
    using System.Collections.Generic;
    using Interfaces;

    /// <summary>
    /// Releases shared target work before individual callers translate or recover the primary failure
    /// </summary>
    public sealed partial class AspectPlan
    {
        /// <summary>
        /// Notifies entered result observers while preserving failures raised by an observer itself
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <param name="invocation">Call containing the primary operation failure</param>
        private void ObserveInvocationFailure<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            List<Exception>? failures = null;
            for (var index = 0; index < invocation.EnteredCount; index++)
            {
                if (invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot) is not ITargetResultObserver observer)
                {
                    continue;
                }

                invocation.Attribute = this.Bindings[index].Attribute;
                try
                {
                    observer.InvocationFailed(in invocation);
                }
                catch (Exception failure)
                {
                    (failures ??= new List<Exception>()).Add(failure);
                }
            }

            if (failures != null)
            {
                failures.Insert(0, invocation.Exception!);
                invocation.ReplaceException(new AggregateException("Operation failure observation failed", failures));
            }
        }
    }
}
