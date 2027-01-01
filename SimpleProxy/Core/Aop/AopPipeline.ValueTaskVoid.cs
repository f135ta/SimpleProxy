#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Generation;
    using Interfaces;
    using System;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Runtime.ExceptionServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Consumes value tasks once and pools internal suspension state without pooling public invocation contexts
    /// </summary>
    public static partial class AopPipeline
    {
        /// <summary>
        /// Runs task-returning operations with a non-allocating completed path for synchronous aspects
        /// </summary>
        /// <typeparam name="TTarget">Generated target contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TInvoker">Generated static task invoker</typeparam>
        /// <param name="target">Target receiving the call</param>
        /// <param name="arguments">Typed argument values</param>
        /// <param name="plan">Bound operation plan</param>
        /// <param name="scope">Proxy-local aspect activation state</param>
        /// <param name="closedMethod">Closed generic method metadata when applicable</param>
        /// <returns>Inline or suspended value task completing after all hooks</returns>
        public static ValueTask InvokeValueTaskVoid<TTarget, TArguments, TInvoker>(TTarget target, TArguments arguments, AspectPlan plan, AspectScope scope, MethodInfo? closedMethod = null) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, ValueTask>
        {
            var invocation = new InvocationContext<TArguments, NoResult>(plan, scope, arguments, closedMethod);

            if (plan.HasAsyncAspects)
            {
                return InvokeValueTaskVoidWithAsyncAspects<TTarget, TArguments, TInvoker>(target, new AsyncInvocationContext<TArguments, NoResult>(invocation), plan);
            }

            Exception? failure = null;
            try
            {
                plan.Before(ref invocation);

                if (!invocation.IsBypassed)
                {
                    var pending = plan.InvokeTarget<TTarget, TArguments, NoResult, ValueTask, TInvoker>(target, ref invocation);

                    if (!pending.IsCompletedSuccessfully)
                    {
                        return CompleteValueTaskVoidAsync(pending, invocation, plan);
                    }

                    // Successful completion is checked before result access so this path cannot block
                    pending.GetAwaiter().GetResult();
                    invocation.SetTargetResult(default);

                    if (plan.HasTargetResultObservers)
                    {
                        plan.ObserveTargetResult(ref invocation);
                    }
                }

                plan.After(ref invocation);
            }
            catch (Exception exception)
            {
                failure = plan.HandleException(ref invocation, exception);
            }

            try
            {
                plan.Finally(ref invocation, failure);
            }
            catch (Exception cleanupFailure)
            {
                return new ValueTask(FailedTask<NoResult>(cleanupFailure));
            }

            return failure != null ? new ValueTask(FailedTask<NoResult>(failure)) : ValueTask.CompletedTask;
        }

        /// <summary>
        /// Awaits a suspended target before running synchronous completion and cleanup hooks
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <param name="pending">Incomplete or failed target task</param>
        /// <param name="invocation">State after entry hooks</param>
        /// <param name="plan">Bound operation plan</param>
        /// <returns>Result after successful completion or recovery</returns>
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        private static async ValueTask CompleteValueTaskVoidAsync<TArguments>(ValueTask pending, InvocationContext<TArguments, NoResult> invocation, AspectPlan plan) where TArguments : struct, IInvocationArguments
        {
            Exception? primaryFailure = null;
            try
            {
                await pending.ConfigureAwait(false);
                invocation.SetTargetResult(default);

                if (plan.HasTargetResultObservers)
                {
                    plan.ObserveTargetResult(ref invocation);
                }
                plan.After(ref invocation);
            }
            catch (Exception failure)
            {
                primaryFailure = plan.HandleException(ref invocation, failure);

                if (primaryFailure == null)
                {
                    return;
                }

                ExceptionDispatchInfo.Capture(primaryFailure).Throw();
                throw;
            }
            finally
            {
                plan.Finally(ref invocation, primaryFailure);
            }
        }

        /// <summary>
        /// Awaits asynchronous entry, target, completion, exception and cleanup hooks without losing state
        /// </summary>
        /// <typeparam name="TTarget">Generated target contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TInvoker">Generated static task invoker</typeparam>
        /// <param name="target">Target receiving the call</param>
        /// <param name="invocation">Reference-backed state used only by asynchronous aspects</param>
        /// <param name="plan">Bound operation plan</param>
        /// <returns>Result after the complete awaited lifecycle</returns>
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        private static async ValueTask InvokeValueTaskVoidWithAsyncAspects<TTarget, TArguments, TInvoker>(TTarget target, AsyncInvocationContext<TArguments, NoResult> invocation, AspectPlan plan) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, ValueTask>
        {
            Exception? primaryFailure = null;
            try
            {
                await plan.BeforeAsync(invocation).ConfigureAwait(false);

                if (!invocation.IsBypassed)
                {
                    await plan.InvokeTarget<TTarget, TArguments, NoResult, ValueTask, TInvoker>(target, ref invocation.Value).ConfigureAwait(false);
                    invocation.Value.SetTargetResult(default);

                    if (plan.HasTargetResultObservers)
                    {
                        plan.ObserveTargetResult(ref invocation.Value);
                    }
                }

                await plan.AfterAsync(invocation).ConfigureAwait(false);
            }
            catch (Exception failure)
            {
                await plan.HandleExceptionAsync(invocation, failure).ConfigureAwait(false);
                primaryFailure = invocation.IsExceptionHandled ? null : invocation.Exception;

                if (primaryFailure == null)
                {
                    return;
                }

                ExceptionDispatchInfo.Capture(primaryFailure).Throw();
                throw;
            }
            finally
            {
                await plan.FinallyAsync(invocation, primaryFailure).ConfigureAwait(false);
            }
        }

    }
}
