#nullable enable
namespace SimpleProxy.Caching
{
    using Core.Aop;
    using Core.Aop.Interfaces;
    using System;
    using System.Collections.Concurrent;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Caches raw target results per proxy with optional awaited sharing of concurrent misses
    /// </summary>
    public sealed partial class CacheInterceptor : AsyncMethodAspect, ITargetResultObserver
    {
        private static readonly InvocationStateKey<PendingState> PendingKey = new InvocationStateKey<PendingState>();
        private static readonly ConditionalWeakTable<object, ConcurrentDictionary<MethodInfo, MethodCache>> Caches = new();
        private readonly TimeProvider Clock;

        /// <summary>
        /// Initializes bounded result caching with an optional deterministic clock
        /// </summary>
        /// <param name="clock">Time source or null for the system clock</param>
        public CacheInterceptor(TimeProvider? clock = null)
        {
            this.Clock = clock ?? TimeProvider.System;
        }

        /// <inheritdoc/>
        public override bool RequiresAsynchronousOperation => false;

        /// <inheritdoc/>
        public override bool UsesAsynchronousHooks(MethodSite site) => site.GetAttribute<CacheAttribute>()?.CoalesceMisses == true;

        /// <inheritdoc/>
        public override void Validate(MethodSite site)
        {
            var attribute = site.GetAttribute<CacheAttribute>() ?? throw new InvalidOperationException("CacheAttribute is required");
            var returnType = site.Method.ReturnType;

            if (attribute.MillisecondsToExpire < 0 || attribute.MaximumEntries <= 0)
            {
                throw new InvalidOperationException("Cache lifetime must be nonnegative and MaximumEntries must be positive");
            }

            if (returnType == typeof(void) || returnType == typeof(Task) || returnType == typeof(ValueTask))
            {
                throw new InvalidOperationException("CacheAttribute requires a result-bearing operation");
            }

            if (attribute.CoalesceMisses && (!returnType.IsGenericType || (returnType.GetGenericTypeDefinition() != typeof(Task<>) && returnType.GetGenericTypeDefinition() != typeof(ValueTask<>))))
            {
                throw new InvalidOperationException("Concurrent cache miss sharing requires Task<T> or ValueTask<T>");
            }

            for (var index = 0; index < site.Parameters.Count; index++)
            {
                var type = site.Parameters[index].ParameterType;

                if (type.IsByRef || (type != typeof(CancellationToken) && !type.ContainsGenericParameters && !ArgumentCacheKey.IsSupported(type)))
                {
                    throw new InvalidOperationException("CacheAttribute requires immutable scalar by-value arguments; use a custom aspect for complex argument snapshot policies");
                }
            }
        }

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            invocation.CancellationToken.ThrowIfCancellationRequested();
            if (invocation.TryGetState(PendingKey, out var existing) && existing.Active)
            {
                return;
            }

            var attribute = invocation.GetOwningAttribute() as CacheAttribute ?? invocation.Site.GetAttribute<CacheAttribute>()!;
            var operations = Caches.GetValue(invocation.GetProxyIdentity(), static _ => new ConcurrentDictionary<MethodInfo, MethodCache>());
            var cache = operations.GetOrAdd(invocation.GetExecutingMethodInfo(), static (_, state) => new MethodCache(state.Attribute.MaximumEntries, TimeSpan.FromMilliseconds(state.Attribute.MillisecondsToExpire), state.Clock), (Attribute: attribute, this.Clock));
            var key = ArgumentCacheKey.Create(ref invocation);

            if (cache.TryBegin(key, attribute.CoalesceMisses, out var value, out var flight, out var owner))
            {
                invocation.Result = ArgumentValue.Cast<object?, TResult>(value);
                invocation.BypassInvocation();
                return;
            }

            invocation.SetState(PendingKey, new PendingState(cache, key, flight, owner));
        }

        /// <inheritdoc/>
        public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
        {
            await base.BeforeAsync(invocation).ConfigureAwait(false);

            if (!invocation.IsBypassed && invocation.TryGetState(PendingKey, out var pending) && pending.Active && !pending.Owner)
            {
                await this.AwaitSharedAsync(invocation, pending).ConfigureAwait(false);
            }
        }

        /// <inheritdoc/>
        public void TargetCompleted<TArguments, TResult>(in InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            if (invocation.TryGetState(PendingKey, out var pending) && pending.Owner && pending.Flight is not { IsCompleted: true })
            {
                object? value = invocation.Result;
                pending.Cache.Set(pending.Key, value);
                pending.Cache.Complete(pending.Key, pending.Flight, new FlightOutcome(value, null, false));
            }
        }

        /// <inheritdoc/>
        public void InvocationFailed<TArguments, TResult>(in InvocationContext<TArguments, TResult> invocation) where TArguments : struct, IInvocationArguments
        {
            if (invocation.TryGetState(PendingKey, out var pending) && pending.Owner && pending.Flight is { IsCompleted: false })
            {
                pending.Cache.Complete(pending.Key, pending.Flight, new FlightOutcome(null, invocation.Exception, false));
            }
        }

        /// <inheritdoc/>
        public override void Finally<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (invocation.TryGetState(PendingKey, out var pending) && pending.Owner && pending.Flight is { IsCompleted: false })
            {
                pending.Cache.Complete(pending.Key, pending.Flight, new FlightOutcome(null, invocation.Exception, invocation.Exception == null));
            }
        }

        /// <summary>
        /// Awaits only the shared target outcome while each caller retains its own hooks and cancellation
        /// </summary>
        /// <typeparam name="TArguments">Generated argument storage</typeparam>
        /// <typeparam name="TResult">Logical result</typeparam>
        /// <param name="invocation">Waiting caller's independent context</param>
        /// <param name="pending">Shared miss registration</param>
        /// <returns>Completion after a shared result or a new producer registration</returns>
        private async ValueTask AwaitSharedAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation, PendingState pending) where TArguments : struct, IInvocationArguments
        {
            while (true)
            {
                var outcome = await pending.Flight!.Completion.Task.WaitAsync(invocation.CancellationToken).ConfigureAwait(false);
                outcome.ThrowIfFailed();

                if (!outcome.Retry)
                {
                    invocation.Result = ArgumentValue.Cast<object?, TResult>(outcome.Value);
                    invocation.BypassInvocation();
                    return;
                }

                // Another aspect bypassed the producer, so no raw target result can be shared
                invocation.SetState(PendingKey, default(PendingState));
                await base.BeforeAsync(invocation).ConfigureAwait(false);

                if (!invocation.TryGetState(PendingKey, out pending) || pending.Owner || invocation.IsBypassed)
                {
                    return;
                }
            }
        }
    }
}
