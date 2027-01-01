#nullable enable

namespace SimpleProxy.Tests.Contracts
{
    using System.Threading.Tasks;
    using SimpleProxy.Caching;
    using Core.Contracts;

    /// <summary>
    /// Exercises built-in contracts declared on interfaces and implementations
    /// </summary>
    internal interface IParameterContractService
    {
        /// <summary>
        /// Gets or sets a nonempty name through its setter contract
        /// </summary>
        string? Name { get; [param: NotEmpty] set; }

        /// <summary>
        /// Reads a non-null argument
        /// </summary>
        /// <param name="value">Required value</param>
        /// <returns>String length</returns>
        int Read([NotNull] string? value);

        /// <summary>
        /// Reads a nonempty argument
        /// </summary>
        /// <param name="value">Required nonempty value</param>
        /// <returns>String length</returns>
        int ReadNonempty([NotEmpty] string? value);

        /// <summary>
        /// Reads a nullable value type without boxing successful null checks
        /// </summary>
        /// <param name="value">Required nullable number</param>
        /// <returns>Number value</returns>
        int ReadNullable([NotNull] int? value);

        /// <summary>
        /// Preserves a required generic argument
        /// </summary>
        /// <typeparam name="T">Argument type</typeparam>
        /// <param name="value">Required value</param>
        /// <returns>Unchanged value</returns>
        T? Generic<T>([NotNull] T? value);

        /// <summary>
        /// Reads implementation-only parameter metadata
        /// </summary>
        /// <param name="value">Implementation-validated value</param>
        /// <returns>String length</returns>
        int Implementation(string? value);

        /// <summary>
        /// Reads a nonempty cached string
        /// </summary>
        /// <param name="value">Required cache key</param>
        /// <returns>Unchanged value</returns>
        [Cache]
        string Cached([NotEmpty] string value);

        /// <summary>
        /// Reads a required argument across an asynchronous boundary
        /// </summary>
        /// <param name="value">Required value</param>
        /// <returns>String length</returns>
        Task<int> ReadAsync([NotNull] string? value);
    }
}
