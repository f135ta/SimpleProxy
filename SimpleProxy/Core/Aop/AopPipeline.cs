#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Reflection;
    using System.Runtime.ExceptionServices;

    /// <summary>
    /// Executes generated typed target invokers with complete aspect lifecycle semantics
    /// </summary>
    public static partial class AopPipeline
    {
        /// <summary>
        /// Runs synchronous aspects and a typed target call without allocating invocation storage
        /// </summary>
        /// <typeparam name="TTarget">Generated target contract</typeparam>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical operation result</typeparam>
        /// <typeparam name="TInvoker">Generated static target invoker</typeparam>
        /// <param name="target">Target receiving the call</param>
        /// <param name="arguments">Arguments updated by hooks and ref/out target parameters</param>
        /// <param name="plan">Bound operation plan</param>
        /// <param name="scope">Proxy-local aspect activation state</param>
        /// <param name="closedMethod">Closed generic method metadata when applicable</param>
        /// <returns>Result after successful completion or explicit recovery</returns>
        public static TResult Invoke<TTarget, TArguments, TResult, TInvoker>(TTarget target, ref TArguments arguments, AspectPlan plan, AspectScope scope, MethodInfo? closedMethod = null) where TArguments : struct, IInvocationArguments where TInvoker : struct, ITargetInvoker<TTarget, TArguments, TResult>
        {
            var invocation = new InvocationContext<TArguments, TResult>(plan, scope, arguments, closedMethod);

            Exception? primaryFailure = null;

            try
            {
                plan.Before(ref invocation);

                if (!invocation.IsBypassed)
                {
                    invocation.SetTargetResult(plan.InvokeTarget<TTarget, TArguments, TResult, TResult, TInvoker>(target, ref invocation));

                    if (plan.HasTargetResultObservers)
                    {
                        plan.ObserveTargetResult(ref invocation);
                    }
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

                if (ReferenceEquals(primaryFailure, failure))
                {
                    throw;
                }

                ExceptionDispatchInfo.Capture(primaryFailure).Throw();
                throw;
            }
            finally
            {
                try
                {
                    plan.Finally(ref invocation, primaryFailure);
                }
                finally
                {
                    arguments = invocation.Arguments;
                }
            }
        }
    }
}
