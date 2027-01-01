#nullable enable
namespace SimpleProxy.Caching
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.ExceptionServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Owns bounded result and in-flight storage without retaining proxy targets
    /// </summary>
    public sealed partial class CacheInterceptor
    {
        /// <summary>
        /// Captures one invocation's store and optional producer/waiter relationship
        /// </summary>
        private readonly struct PendingState
        {
            internal readonly MethodCache Cache;
            internal readonly ArgumentCacheKey Key;
            internal readonly PendingCall? Flight;
            internal readonly bool Owner;
            internal readonly bool Active;

            /// <summary>
            /// Captures an independent call's miss state
            /// </summary>
            /// <param name="cache">Proxy-local operation store</param>
            /// <param name="key">Immutable argument snapshot</param>
            /// <param name="flight">Optional shared producer</param>
            /// <param name="owner">Whether this invocation executes the target</param>
            internal PendingState(MethodCache cache, ArgumentCacheKey key, PendingCall? flight, bool owner)
            {
                this.Cache = cache;
                this.Key = key;
                this.Flight = flight;
                this.Owner = owner;
                this.Active = true;
            }
        }

        /// <summary>
        /// Shares an outcome as a successful task so abandoned waiters do not create unobserved task failures
        /// </summary>
        private sealed class PendingCall
        {
            internal readonly TaskCompletionSource<FlightOutcome> Completion = new TaskCompletionSource<FlightOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>
            /// Gets whether the producer has published its outcome
            /// </summary>
            internal bool IsCompleted => this.Completion.Task.IsCompleted;

        }

        /// <summary>
        /// Retains raw success, a preserved failure, or retry when another aspect bypasses the target
        /// </summary>
        private readonly struct FlightOutcome
        {
            internal readonly object? Value;
            internal readonly bool Retry;
            private readonly ExceptionDispatchInfo? Failure;

            /// <summary>
            /// Captures a producer outcome without faulting its internal completion task
            /// </summary>
            /// <param name="value">Raw target result</param>
            /// <param name="failure">Producer failure or cancellation</param>
            /// <param name="retry">Whether no target result was produced</param>
            internal FlightOutcome(object? value, Exception? failure, bool retry)
            {
                this.Value = value;
                this.Retry = retry;
                this.Failure = failure == null ? null : ExceptionDispatchInfo.Capture(failure);
            }

            /// <summary>
            /// Propagates the producer failure through each waiter's own exception hooks
            /// </summary>
            internal void ThrowIfFailed() => this.Failure?.Throw();
        }

        /// <summary>
        /// Bounds completed entries and shared distinct misses with absolute expiry and LRU eviction
        /// </summary>
        private sealed class MethodCache
        {
            private readonly Dictionary<ArgumentCacheKey, LinkedListNode<Entry>> Entries = new();
            private readonly LinkedList<Entry> Recent = new();
            private Dictionary<ArgumentCacheKey, PendingCall>? Flights;
            private readonly int Capacity;
            private readonly TimeSpan Lifetime;
            private readonly TimeProvider Clock;

            /// <summary>
            /// Initializes a proxy-local operation store
            /// </summary>
            /// <param name="capacity">Entry and shared distinct-miss limit</param>
            /// <param name="lifetime">Absolute expiry or zero</param>
            /// <param name="clock">Monotonic time source</param>
            internal MethodCache(int capacity, TimeSpan lifetime, TimeProvider clock)
            {
                this.Capacity = capacity;
                this.Lifetime = lifetime;
                this.Clock = clock;
            }

            /// <summary>
            /// Atomically reads a live entry or registers a bounded producer/waiter relationship
            /// </summary>
            /// <param name="key">Captured arguments</param>
            /// <param name="coalesce">Whether misses may share target execution</param>
            /// <param name="value">Cached raw result</param>
            /// <param name="flight">Shared producer when enabled and within capacity</param>
            /// <param name="owner">Whether the caller should execute the target</param>
            /// <returns>Whether a completed cached value exists</returns>
            internal bool TryBegin(ArgumentCacheKey key, bool coalesce, out object? value, out PendingCall? flight, out bool owner)
            {
                lock (this.Entries)
                {
                    if (this.Entries.TryGetValue(key, out var node))
                    {
                        this.Recent.Remove(node);

                        if (this.Lifetime == TimeSpan.Zero || this.Clock.GetElapsedTime(node.Value.Created) < this.Lifetime)
                        {
                            this.Recent.AddLast(node);
                            value = node.Value.Value;
                            flight = null;
                            owner = false;
                            return true;
                        }

                        this.Entries.Remove(key);
                    }

                    value = null;
                    flight = null;
                    owner = true;

                    if (coalesce)
                    {
                        this.Flights ??= new Dictionary<ArgumentCacheKey, PendingCall>();

                        if (this.Flights.TryGetValue(key, out flight))
                        {
                            owner = false;
                        }
                        else if (this.Flights.Count < this.Capacity)
                        {
                            flight = new PendingCall();
                            this.Flights.Add(key, flight);
                        }
                    }

                    return false;
                }
            }

            /// <summary>
            /// Stores only raw successful target results
            /// </summary>
            /// <param name="key">Captured arguments</param>
            /// <param name="value">Raw completed result</param>
            internal void Set(ArgumentCacheKey key, object? value)
            {
                lock (this.Entries)
                {
                    if (this.Entries.Remove(key, out var previous))
                    {
                        this.Recent.Remove(previous);
                    }

                    if (this.Entries.Count >= this.Capacity)
                    {
                        var oldest = this.Recent.First!;
                        this.Entries.Remove(oldest.Value.Key);
                        this.Recent.RemoveFirst();
                    }

                    var entry = new Entry(key, value, this.Clock.GetTimestamp());
                    this.Entries.Add(key, this.Recent.AddLast(entry));
                }
            }

            /// <summary>
            /// Detaches the completed producer before releasing its continuations
            /// </summary>
            /// <param name="key">Captured arguments</param>
            /// <param name="flight">Producer registration or null for an unshared miss</param>
            /// <param name="outcome">Shared raw outcome</param>
            internal void Complete(ArgumentCacheKey key, PendingCall? flight, FlightOutcome outcome)
            {
                if (flight == null)
                {
                    return;
                }

                lock (this.Entries)
                {
                    if (this.Flights != null && this.Flights.TryGetValue(key, out var existing) && ReferenceEquals(existing, flight))
                    {
                        this.Flights.Remove(key);
                    }
                }

                flight.Completion.TrySetResult(outcome);
            }
        }

        /// <summary>
        /// Retains an immutable completed result entry and its absolute creation timestamp
        /// </summary>
        private readonly struct Entry
        {
            internal readonly ArgumentCacheKey Key;
            internal readonly object? Value;
            internal readonly long Created;

            /// <summary>
            /// Captures the result at successful target completion
            /// </summary>
            /// <param name="key">Immutable arguments</param>
            /// <param name="value">Raw result</param>
            /// <param name="created">Monotonic timestamp</param>
            internal Entry(ArgumentCacheKey key, object? value, long created)
            {
                this.Key = key;
                this.Value = value;
                this.Created = created;
            }
        }
    }
}
