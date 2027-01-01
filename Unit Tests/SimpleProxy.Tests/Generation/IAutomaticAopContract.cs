namespace SimpleProxy.Tests.Generation
{
    using System;

    /// <summary>
    /// Exercises automatic generation of a closed internal generic interface
    /// </summary>
    /// <typeparam name="T">Operation value type</typeparam>
    internal interface IAutomaticAopContract<T> : IDisposable
    {
        /// <summary>
        /// Returns the supplied value
        /// </summary>
        /// <param name="value">Supplied value</param>
        /// <returns>Unchanged value</returns>
        T Echo(T value);
    }
}
