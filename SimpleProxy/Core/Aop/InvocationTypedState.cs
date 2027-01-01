namespace SimpleProxy.Core.Aop
{
    /// <summary>
    /// Holds a managed or overflow state value in its exact generic field type
    /// </summary>
    /// <typeparam name="T">Stored state type</typeparam>
    internal sealed class InvocationTypedState<T> : InvocationStateValue
    {
        internal T Value;

        /// <summary>
        /// Captures an unboxed state value and its key
        /// </summary>
        /// <param name="key">Owning key</param>
        /// <param name="value">Current state value</param>
        internal InvocationTypedState(InvocationStateKey<T> key, T value) : base(key)
        {
            this.Value = value;
        }
    }
}
