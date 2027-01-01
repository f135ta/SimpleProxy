#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Collections.Generic;
    using System.Runtime.ExceptionServices;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Executes bound hooks without allocating a context, argument array or ordering iterator per call
    /// </summary>
    public sealed partial class AspectPlan
    {
        private readonly AspectBinding[] Bindings;
        private readonly AspectOrder Order;
        private AspectPlan?[]? Variants;

        /// <summary>
        /// Initializes shared operation metadata without retaining resolved aspect instances
        /// </summary>
        /// <param name="site">Cached operation metadata</param>
        /// <param name="bindings">Immutable registrations in entry order</param>
        /// <param name="order">Successful completion ordering policy</param>
        /// <param name="features">Awaited and observer feature bits for the resolved aspect types</param>
        internal AspectPlan(MethodSite site, AspectBinding[] bindings, AspectOrder order, int features = 0)
        {
            this.Site = site;
            this.Bindings = bindings;
            this.Order = order;
            this.HasAsyncAspects = (features & 1) != 0;
            this.HasTargetResultObservers = (features & 2) != 0;
            this.HasTargetInvocationObservers = (features & 4) != 0;
        }

        /// <summary>
        /// Resolves and validates actual scoped instances before selecting a reusable feature variant
        /// </summary>
        /// <param name="scope">Proxy-local aspect activation state</param>
        /// <param name="slotCount">Selected contract-local activation slot count</param>
        /// <returns>Shared plan matching the actual resolved aspect capabilities</returns>
        internal AspectPlan Bind(AspectScope scope, int slotCount)
        {
            var features = GetFeatures(this.Site, this.Bindings, scope, slotCount);

            if (features == 0)
            {
                return this;
            }

            var variants = Volatile.Read(ref this.Variants);

            if (variants == null)
            {
                variants = Interlocked.CompareExchange(ref this.Variants, new AspectPlan?[8], null) ?? this.Variants;
            }

            var existing = Volatile.Read(ref variants[features]);
            return existing ?? Interlocked.CompareExchange(ref variants[features], new AspectPlan(this.Site, this.Bindings, this.Order, features), null) ?? variants[features]!;
        }

        /// <summary>
        /// Resolves one independently selected operation before evaluating later stateful predicates
        /// </summary>
        /// <param name="site">Cached operation metadata</param>
        /// <param name="bindings">Registrations selected for this operation</param>
        /// <param name="order">Successful completion ordering</param>
        /// <param name="scope">Proxy-local aspect activation state</param>
        /// <param name="slotCount">Dense activation slots discovered so far</param>
        /// <returns>Independent operation plan with actual aspect capabilities</returns>
        internal static AspectPlan CreateBound(MethodSite site, AspectBinding[] bindings, AspectOrder order, AspectScope scope, int slotCount) => new AspectPlan(site, bindings, order, GetFeatures(site, bindings, scope, slotCount));

        /// <summary>
        /// Validates each actual aspect without storing a scope or resolved service in shared metadata
        /// </summary>
        /// <param name="site">Cached operation metadata</param>
        /// <param name="bindings">Selected immutable registrations</param>
        /// <param name="scope">Proxy-local activation state</param>
        /// <param name="slotCount">Selected contract-local activation slot count</param>
        /// <returns>Awaited and target-observer feature bits</returns>
        private static int GetFeatures(MethodSite site, AspectBinding[] bindings, AspectScope scope, int slotCount)
        {
            var features = 0;
            foreach (var binding in bindings)
            {
                var aspect = scope.Resolve(binding.Registration, binding.InstanceSlot, slotCount);
                aspect.Validate(site);

                if (aspect is IAsyncMethodAspect asynchronous && aspect.UsesAsynchronousHooks(site))
                {
                    if (!site.IsAsynchronous && asynchronous.RequiresAsynchronousOperation)
                    {
                        throw new InvalidOperationException("Awaited aspects cannot be applied to a synchronous operation; use a Task or ValueTask return type");
                    }

                    if (site.IsAsynchronous)
                    {
                        features |= 1;
                    }
                }

                if (aspect is ITargetInvocationObserver)
                {
                    features |= 4;
                }

                if (aspect is ITargetResultObserver)
                {
                    features |= 2;
                }
            }

            return features;
        }

        /// <summary>
        /// Gets cached operation metadata
        /// </summary>
        internal MethodSite Site { get; }

        /// <summary>
        /// Gets whether any aspect requires awaited hooks
        /// </summary>
        internal bool HasAsyncAspects { get; }

        /// <summary>
        /// Gets whether the target can use the generated direct-call path
        /// </summary>
        public bool IsEmpty => this.Bindings.Length == 0;

        /// <summary>
        /// Gets whether successful target results have optional observers
        /// </summary>
        internal bool HasTargetResultObservers { get; }

        /// <summary>
        /// Gets whether target invocation needs ambient state observers
        /// </summary>
        private bool HasTargetInvocationObservers { get; }

        /// <summary>
        /// Observes a successful logical target result before ordinary completion hooks execute
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical target result</typeparam>
        /// <param name="invocation">State after actual target completion</param>
        internal void ObserveTargetResult<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            for (var index = 0; index < invocation.EnteredCount; index++)
            {
                if (invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot) is ITargetResultObserver observer)
                {
                    invocation.Attribute = this.Bindings[index].Attribute;
                    observer.TargetCompleted(in invocation);
                }
            }
        }

        /// <summary>
        /// Runs entry hooks and records partial entry for reliable cleanup
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        internal void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            invocation.Stage = InvocationStage.Before;
            for (var index = 0; index < this.Bindings.Length; index++)
            {
                invocation.Attribute = this.Bindings[index].Attribute;
                invocation.EnteredCount = index + 1;
                invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot).Before(ref invocation);
            }

            invocation.Stage = InvocationStage.Target;
        }

        /// <summary>
        /// Runs successful completion hooks in the configured order
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state with the target result</param>
        internal void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            invocation.Stage = InvocationStage.After;
            for (var position = 0; position < invocation.EnteredCount; position++)
            {
                var index = this.Order == AspectOrder.Nested ? invocation.EnteredCount - position - 1 : position;
                invocation.Attribute = this.Bindings[index].Attribute;
                invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot).After(ref invocation);
            }
        }

        /// <summary>
        /// Lets entered aspects observe or recover a failure while retaining handler errors
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        /// <param name="failure">Failure raised before completion</param>
        /// <returns>Failure to propagate or null after explicit recovery</returns>
        internal Exception? HandleException<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation, Exception failure) where TArguments : struct, IInvocationArguments
        {
            invocation.SetException(failure);

            if (this.HasTargetResultObservers)
            {
                this.ObserveInvocationFailure(ref invocation);
            }

            for (var index = invocation.EnteredCount - 1; index >= 0; index--)
            {
                invocation.Attribute = this.Bindings[index].Attribute;
                try
                {
                    invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot).OnException(ref invocation);
                }
                catch (Exception handlerFailure)
                {
                    invocation.ReplaceException(new AggregateException(invocation.Exception!, handlerFailure));
                }
            }

            return invocation.IsExceptionHandled ? null : invocation.Exception;
        }

        /// <summary>
        /// Cleans every entered aspect and preserves both primary and cleanup failures
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        /// <param name="primaryFailure">Failure already propagating from the operation</param>
        internal void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation, Exception? primaryFailure) where TArguments : struct, IInvocationArguments
        {
            invocation.Stage = InvocationStage.Finally;
            List<Exception>? failures = null;
            for (var index = invocation.EnteredCount - 1; index >= 0; index--)
            {
                invocation.Attribute = this.Bindings[index].Attribute;
                try
                {
                    invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot).Finally(ref invocation);
                }
                catch (Exception cleanupFailure)
                {
                    AddCleanupFailure(ref failures, primaryFailure, cleanupFailure);
                }
            }

            ThrowCleanupFailures(failures);
        }

        /// <summary>
        /// Awaits entry hooks before allowing target execution
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        /// <returns>Completion after all entry hooks finish</returns>
        internal async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            invocation.Value.Stage = InvocationStage.Before;
            for (var index = 0; index < this.Bindings.Length; index++)
            {
                invocation.Value.Attribute = this.Bindings[index].Attribute;
                invocation.Value.EnteredCount = index + 1;

                if (invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot) is IAsyncMethodAspect asynchronous)
                {
                    await asynchronous.BeforeAsync(invocation).ConfigureAwait(false);
                }
                else
                {
                    invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot).Before(ref invocation.Value);
                }
            }

            invocation.Value.Stage = InvocationStage.Target;
        }

        /// <summary>
        /// Awaits successful completion hooks in the configured order
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">State containing the logical result</param>
        /// <returns>Completion after all completion hooks finish</returns>
        internal async ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            invocation.Value.Stage = InvocationStage.After;
            for (var position = 0; position < invocation.Value.EnteredCount; position++)
            {
                var index = this.Order == AspectOrder.Nested ? invocation.Value.EnteredCount - position - 1 : position;
                invocation.Value.Attribute = this.Bindings[index].Attribute;

                if (invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot) is IAsyncMethodAspect asynchronous)
                {
                    await asynchronous.AfterAsync(invocation).ConfigureAwait(false);
                }
                else
                {
                    invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot).After(ref invocation.Value);
                }
            }

        }

        /// <summary>
        /// Awaits exception hooks while preserving invocation updates on the failure path
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        /// <param name="failure">Failure raised by the operation</param>
        /// <returns>Completion after failure handling finishes</returns>
        internal async ValueTask HandleExceptionAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation, Exception failure) where TArguments : struct, IInvocationArguments
        {
            invocation.Value.SetException(failure);

            if (this.HasTargetResultObservers)
            {
                this.ObserveInvocationFailure(ref invocation.Value);
            }

            for (var index = invocation.Value.EnteredCount - 1; index >= 0; index--)
            {
                invocation.Value.Attribute = this.Bindings[index].Attribute;
                try
                {
                    if (invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot) is IAsyncMethodAspect asynchronous)
                    {
                        await asynchronous.OnExceptionAsync(invocation).ConfigureAwait(false);
                    }
                    else
                    {
                        invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot).OnException(ref invocation.Value);
                    }
                }
                catch (Exception handlerFailure)
                {
                    invocation.ReplaceException(new AggregateException(invocation.Exception!, handlerFailure));
                }
            }

        }

        /// <summary>
        /// Awaits cleanup for every entered aspect and retains all cleanup failures
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="invocation">Isolated call state</param>
        /// <param name="primaryFailure">Failure already propagating from the operation</param>
        /// <returns>Completion after cleanup succeeds</returns>
        internal async ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation, Exception? primaryFailure) where TArguments : struct, IInvocationArguments
        {
            invocation.Value.Stage = InvocationStage.Finally;
            List<Exception>? failures = null;
            for (var index = invocation.Value.EnteredCount - 1; index >= 0; index--)
            {
                invocation.Value.Attribute = this.Bindings[index].Attribute;
                try
                {
                    if (invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot) is IAsyncMethodAspect asynchronous)
                    {
                        await asynchronous.FinallyAsync(invocation).ConfigureAwait(false);
                    }
                    else
                    {
                        invocation.Value.Scope.GetAspect(this.Bindings[index].InstanceSlot).Finally(ref invocation.Value);
                    }
                }
                catch (Exception cleanupFailure)
                {
                    AddCleanupFailure(ref failures, primaryFailure, cleanupFailure);
                }
            }

            ThrowCleanupFailures(failures);
        }

        /// <summary>
        /// Creates exceptional-path storage only after cleanup actually fails
        /// </summary>
        /// <param name="failures">Existing exceptional-path storage</param>
        /// <param name="primaryFailure">Operation failure to retain</param>
        /// <param name="cleanupFailure">Additional cleanup failure</param>
        private static void AddCleanupFailure(ref List<Exception>? failures, Exception? primaryFailure, Exception cleanupFailure)
        {
            if (failures == null)
            {
                failures = new List<Exception>();

                if (primaryFailure != null)
                {
                    failures.Add(primaryFailure);
                }
            }

            failures.Add(cleanupFailure);
        }

        /// <summary>
        /// Propagates a single cleanup failure or an aggregate retaining every failure
        /// </summary>
        /// <param name="failures">Failures collected during cleanup</param>
        private static void ThrowCleanupFailures(List<Exception>? failures)
        {
            if (failures == null)
            {
                return;
            }

            if (failures.Count == 1)
            {
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            }

            throw new AggregateException(failures);
        }
    }
}
