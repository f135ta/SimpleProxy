namespace SimpleProxy.Core.Aop.Interfaces
{
    using System;

    /// <summary>
    /// Provides typed access to generated argument storage without an object array
    /// </summary>
    public interface IInvocationArguments
    {
        /// <summary>
        /// Tests generated argument storage for null without boxing value arguments
        /// </summary>
        /// <param name="index">Zero-based argument position</param>
        /// <returns>Whether the current argument is null</returns>
        bool IsNull(int index);

        /// <summary>
        /// Gets the number of arguments in the operation
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Reads an argument using its requested type
        /// </summary>
        /// <typeparam name="T">Requested argument type</typeparam>
        /// <param name="index">Zero-based argument position</param>
        /// <returns>Argument value at the position</returns>
        T Get<T>(int index);

        /// <summary>
        /// Replaces an argument using its supplied type
        /// </summary>
        /// <typeparam name="T">Supplied argument type</typeparam>
        /// <param name="index">Zero-based argument position</param>
        /// <param name="value">Replacement argument value</param>
        void Set<T>(int index, T value);

        /// <summary>
        /// Gets the declared argument type without inspecting runtime values
        /// </summary>
        /// <param name="index">Zero-based argument position</param>
        /// <returns>Declared argument type</returns>
        Type GetArgumentType(int index);
    }
}
