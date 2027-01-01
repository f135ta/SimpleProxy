namespace SimpleProxy.Core.Aop
{
    /// <summary>
    /// Retains a typed value's identity when several aspect states share overflow storage
    /// </summary>
    internal abstract class InvocationStateValue
    {
        /// <summary>
        /// Captures the immutable key identity
        /// </summary>
        /// <param name="key">Owning typed key</param>
        protected InvocationStateValue(object key)
        {
            this.Key = key;
        }

        /// <summary>
        /// Gets the owning key without boxing its value
        /// </summary>
        internal object Key { get; }

    }
}
