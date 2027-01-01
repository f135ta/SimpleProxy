#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Reflection;
    using System.Runtime.ExceptionServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Specializes task calls so completed operations reuse target tasks when their results remain unchanged
    /// </summary>
    public static partial class AopPipeline
    {
        /// <summary>
        /// Runs task-returning operations with a non-allocating completed path for synchronous aspects
        /// </summary>
        /// <typeparam name="TTarget">Generated target contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <typeparam name="TInvoker">Generated static task invoker</typeparam>
        /// <param name="target">Target receiving the call</param>
        /// <param name="arguments">Typed argument values</param>
        /// <param name="plan">Bound operation plan</param>
        /// <param name="scope">Proxy-local aspect activation state</param>
        /// <param name="closedMethod">Closed generic method metadata when applicable</param>
        /// <returns>Original or replacement task completing after all hooks</returns>
        public static Task<TResult> InvokeTask<TTarget, TArguments, TResult, TInvoker>(TTarget target, TArguments arguments, AspectPlan plan, AspectScope scope, MethodInfo? closedMethod = null) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, Task<TResult>>
        {
            var invocation = new InvocationContext<TArguments, TResult>(plan, scope, arguments, closedMethod);

            if (plan.HasAsyncAspects)
            {
                return InvokeTaskWithAsyncAspects<TTarget, TArguments, TResult, TInvoker>(target, new AsyncInvocationContext<TArguments, TResult>(invocation), plan);
            }

            Task<TResult>? pending = null;
            Exception? failure = null;
            try
            {
                plan.Before(ref invocation);

                if (!invocation.IsBypassed)
                {
                    pending = plan.InvokeTarget<TTarget, TArguments, TResult, Task<TResult>, TInvoker>(target, ref invocation) ?? throw new InvalidOperationException("The target returned a null task");

                    if (!pending.IsCompletedSuccessfully)
                    {
                        return CompleteTaskAsync(pending, invocation, plan);
                    }

                    // Successful completion is checked before result access so this path cannot block
                    invocation.SetTargetResult(pending.GetAwaiter().GetResult());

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
                return FailedTask<TResult>(cleanupFailure);
            }

            return failure != null ? FailedTask<TResult>(failure) : (!invocation.IsBypassed && !invocation.IsResultChanged && pending != null ? pending : Task.FromResult(invocation.Result));
        }

        /// <summary>
        /// Awaits a suspended target before running synchronous completion and cleanup hooks
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="pending">Incomplete or failed target task</param>
        /// <param name="invocation">State after entry hooks</param>
        /// <param name="plan">Bound operation plan</param>
        /// <returns>Result after successful completion or recovery</returns>
        private static async Task<TResult> CompleteTaskAsync<TArguments, TResult>(Task<TResult> pending, InvocationContext<TArguments, TResult> invocation, AspectPlan plan) where TArguments : struct, IInvocationArguments
        {
            Exception? primaryFailure = null;
            try
            {
                invocation.SetTargetResult(await pending.ConfigureAwait(false));

                if (plan.HasTargetResultObservers)
                {
                    plan.ObserveTargetResult(ref invocation);
                }
                plan.After(ref invocation);
                return invocation.Result;
            }
            catch (Exception failure)
            {
                primaryFailure = plan.HandleException(ref invocation, failure);

                if (primaryFailure == null)
                {
                    return invocation.Result;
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
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <typeparam name="TInvoker">Generated static task invoker</typeparam>
        /// <param name="target">Target receiving the call</param>
        /// <param name="invocation">Reference-backed state used only by asynchronous aspects</param>
        /// <param name="plan">Bound operation plan</param>
        /// <returns>Result after the complete awaited lifecycle</returns>
        private static async Task<TResult> InvokeTaskWithAsyncAspects<TTarget, TArguments, TResult, TInvoker>(TTarget target, AsyncInvocationContext<TArguments, TResult> invocation, AspectPlan plan) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, Task<TResult>>
        {
            Exception? primaryFailure = null;
            try
            {
                await plan.BeforeAsync(invocation).ConfigureAwait(false);

                if (!invocation.IsBypassed)
                {
                    var result = await (plan.InvokeTarget<TTarget, TArguments, TResult, Task<TResult>, TInvoker>(target, ref invocation.Value) ?? throw new InvalidOperationException("The target returned a null task")).ConfigureAwait(false);
                    invocation.Value.SetTargetResult(result);

                    if (plan.HasTargetResultObservers)
                    {
                        plan.ObserveTargetResult(ref invocation.Value);
                    }
                }

                await plan.AfterAsync(invocation).ConfigureAwait(false);
                return invocation.Result;
            }
            catch (Exception failure)
            {
                await plan.HandleExceptionAsync(invocation, failure).ConfigureAwait(false);
                primaryFailure = invocation.IsExceptionHandled ? null : invocation.Exception;

                if (primaryFailure == null)
                {
                    return invocation.Result;
                }

                ExceptionDispatchInfo.Capture(primaryFailure).Throw();
                throw;
            }
            finally
            {
                await plan.FinallyAsync(invocation, primaryFailure).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Creates exceptional-path tasks while preserving cancellation status and token identity
        /// </summary>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <param name="failure">Failure to expose through the task</param>
        /// <returns>Faulted or canceled task</returns>
        private static Task<TResult> FailedTask<TResult>(Exception failure)
        {
            if (failure is OperationCanceledException canceled)
            {
                var completion = new TaskCompletionSource<TResult>();
                completion.SetCanceled(canceled.CancellationToken);
                return completion.Task;
            }

            return Task.FromException<TResult>(failure);
        }
    }
}
