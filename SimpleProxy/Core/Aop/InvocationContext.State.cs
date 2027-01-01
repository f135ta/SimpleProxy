#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Threading;

    /// <summary>
    /// Keeps a first small scalar inline and spills additional typed values only when required
    /// </summary>
    /// <typeparam name="TArguments">Generated argument storage</typeparam>
    /// <typeparam name="TResult">Logical operation result</typeparam>
    public partial struct InvocationContext<TArguments, TResult>
    {
        /// <summary>
        /// Stores typed state for this call; mutations must follow the serialized aspect lifecycle
        /// </summary>
        /// <typeparam name="T">Exact state type</typeparam>
        /// <param name="key">Reusable key owned by the aspect</param>
        /// <param name="value">Value to store</param>
        public void SetState<T>(InvocationStateKey<T> key, T value)
        {
            ArgumentNullException.ThrowIfNull(key);
            var storage = Volatile.Read(ref this.TemporaryData);

            if (InvocationStateKey<T>.CanInline && ReferenceEquals(storage, key))
            {
                this.InlineState = 0;
                Unsafe.As<long, T>(ref this.InlineState) = value;
                return;
            }

            if (storage is InvocationTypedState<T> existing && ReferenceEquals(existing.Key, key))
            {
                existing.Value = value;
                return;
            }

            if (storage == null)
            {
                if (InvocationStateKey<T>.CanInline)
                {
                    this.InlineState = 0;
                    Unsafe.As<long, T>(ref this.InlineState) = value;
                    Volatile.Write(ref this.TemporaryData, key);
                }
                else
                {
                    Volatile.Write(ref this.TemporaryData, new InvocationTypedState<T>(key, value));
                }

                return;
            }

            var dictionary = this.GetStateDictionary();
            lock (dictionary)
            {
                if (dictionary.TryGetValue(key, out var entry) && entry is InvocationTypedState<T> typed)
                {
                    typed.Value = value;
                }
                else
                {
                    dictionary[key] = new InvocationTypedState<T>(key, value);
                }
            }
        }

        /// <summary>
        /// Reads typed state without boxing, distinguishing a missing value from its default
        /// </summary>
        /// <typeparam name="T">Exact state type</typeparam>
        /// <param name="key">Reusable key owned by the aspect</param>
        /// <param name="value">Stored value when present</param>
        /// <returns>Whether this call contains the key</returns>
        public readonly bool TryGetState<T>(InvocationStateKey<T> key, out T value)
        {
            ArgumentNullException.ThrowIfNull(key);
            var storage = Volatile.Read(in this.TemporaryData);

            if (InvocationStateKey<T>.CanInline && ReferenceEquals(storage, key))
            {
                var bits = this.InlineState;
                value = Unsafe.As<long, T>(ref bits);
                return true;
            }

            if (storage is InvocationTypedState<T> typed && ReferenceEquals(typed.Key, key))
            {
                value = typed.Value;
                return true;
            }

            if (storage is Dictionary<object, object?> dictionary)
            {
                lock (dictionary)
                {
                    if (dictionary.TryGetValue(key, out var entry) && entry is InvocationTypedState<T> found)
                    {
                        value = found.Value;
                        return true;
                    }
                }
            }

            value = default!;
            return false;
        }

        /// <summary>
        /// Promotes an inline value or typed holder to shared legacy/typed overflow storage
        /// </summary>
        /// <returns>Published dictionary preserving every previously stored value</returns>
        private Dictionary<object, object?> GetStateDictionary()
        {
            while (true)
            {
                var storage = Volatile.Read(ref this.TemporaryData);

                if (storage is Dictionary<object, object?> dictionary)
                {
                    return dictionary;
                }

                var created = new Dictionary<object, object?>();

                if (storage is IInvocationStateKey inline)
                {
                    created.Add(inline, inline.Materialize(this.InlineState));
                }
                else if (storage is InvocationStateValue typed)
                {
                    created.Add(typed.Key, typed);
                }

                if (ReferenceEquals(Interlocked.CompareExchange(ref this.TemporaryData, created, storage), storage))
                {
                    return created;
                }
            }
        }
    }
}
