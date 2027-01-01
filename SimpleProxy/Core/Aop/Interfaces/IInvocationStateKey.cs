namespace SimpleProxy.Core.Aop.Interfaces
{
    /// <summary>
    /// Moves an inline scalar into typed overflow storage when another state value is needed
    /// </summary>
    internal interface IInvocationStateKey
    {
        /// <summary>
        /// Captures a scalar previously written using the key's exact closed value type
        /// </summary>
        /// <param name="bits">Inline scalar representation</param>
        /// <returns>Typed value holder retaining this key</returns>
        object Materialize(long bits);
    }
}
