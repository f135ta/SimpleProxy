#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using Interfaces;

    /// <summary>
    /// Scopes optional ambient observers around target invocation while retaining a direct default path
    /// </summary>
    public sealed partial class AspectPlan
    {
        /// <summary>
        /// Invokes the typed target directly unless an aspect explicitly needs a target boundary
        /// </summary>
        /// <typeparam name="TTarget">Generated contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <typeparam name="TReturn">Raw result or awaitable</typeparam>
        /// <typeparam name="TInvoker">Static generated invoker</typeparam>
        /// <param name="target">Service receiving the call</param>
        /// <param name="invocation">Current call state</param>
        /// <returns>Raw target value or awaitable</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal TReturn InvokeTarget<TTarget, TArguments, TResult, TReturn, TInvoker>(TTarget target, ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, TReturn> => this.HasTargetInvocationObservers ? this.InvokeObservedTarget<TTarget, TArguments, TResult, TReturn, TInvoker>(target, ref invocation) : TInvoker.Invoke(target, ref invocation.Arguments);

        /// <summary>
        /// Restores every entered target observer even if another observer or the target throws
        /// </summary>
        /// <typeparam name="TTarget">Generated contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <typeparam name="TReturn">Raw result or awaitable</typeparam>
        /// <typeparam name="TInvoker">Static generated invoker</typeparam>
        /// <param name="target">Service receiving the call</param>
        /// <param name="invocation">Current call state</param>
        /// <returns>Raw target value or awaitable</returns>
        private TReturn InvokeObservedTarget<TTarget, TArguments, TResult, TReturn, TInvoker>(TTarget target, ref InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, TReturn>
        {
            var entered = 0;
            Exception? failure = null;
            try
            {
                for (var index = 0; index < invocation.EnteredCount; index++)
                {
                    entered = index + 1;

                    if (invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot) is ITargetInvocationObserver observer)
                    {
                        invocation.Attribute = this.Bindings[index].Attribute;
                        observer.TargetStarting(ref invocation);
                    }
                }

                return TInvoker.Invoke(target, ref invocation.Arguments);
            }
            catch (Exception targetFailure)
            {
                failure = targetFailure;
                throw;
            }
            finally
            {
                List<Exception>? cleanupFailures = null;
                for (var index = entered - 1; index >= 0; index--)
                {
                    if (invocation.Scope.GetAspect(this.Bindings[index].InstanceSlot) is not ITargetInvocationObserver observer)
                    {
                        continue;
                    }

                    invocation.Attribute = this.Bindings[index].Attribute;
                    try
                    {
                        observer.TargetReturned(ref invocation);
                    }
                    catch (Exception cleanupFailure)
                    {
                        (cleanupFailures ??= new List<Exception>()).Add(cleanupFailure);
                    }
                }

                if (cleanupFailures != null)
                {
                    if (failure != null)
                    {
                        cleanupFailures.Insert(0, failure);
                    }

                    throw new AggregateException("Target ambient state could not be restored", cleanupFailures);
                }
            }
        }
    }
}
