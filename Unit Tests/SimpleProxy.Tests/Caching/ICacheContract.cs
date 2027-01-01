#nullable enable

namespace SimpleProxy.Tests.Caching
{
    using System.Threading;
    using System;
    using System.Threading.Tasks;
    using SimpleProxy.Caching;

    /// <summary>
    /// Exercises result caching across arguments, overloads, generics and asynchronous completion
    /// </summary>
    internal interface ICacheContract
    {
        /// <summary>
        /// Returns a result requiring no argument snapshot allocation
        /// </summary>
        /// <returns>Constant target result</returns>
        [Cache]
        int Constant();

        /// <summary>
        /// Observes floating-point bit patterns
        /// </summary>
        /// <param name="value">Floating-point argument</param>
        /// <returns>Exact floating-point representation</returns>
        [Cache]
        long Floating(double value);

        /// <summary>
        /// Observes decimal scale bits
        /// </summary>
        /// <param name="value">Decimal argument</param>
        /// <returns>Decimal representation flags</returns>
        [Cache]
        int DecimalFlags(decimal value);

        /// <summary>
        /// Observes date kind independently of ticks
        /// </summary>
        /// <param name="value">Date argument</param>
        /// <returns>Declared date kind</returns>
        [Cache]
        DateTimeKind DateKind(DateTime value);

        /// <summary>
        /// Observes the offset independently of the represented instant
        /// </summary>
        /// <param name="value">Offset date argument</param>
        /// <returns>Offset minutes</returns>
        [Cache]
        int OffsetMinutes(DateTimeOffset value);

        /// <summary>
        /// Reads a cached integer result
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Incremented value</returns>
        [Cache]
        int Read(int value);

        /// <summary>
        /// Reads a distinct cached string overload
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Annotated text</returns>
        [Cache]
        string Read(string value);

        /// <summary>
        /// Returns a cacheable null result
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Null</returns>
        [Cache]
        string? Null(int value);

        /// <summary>
        /// Returns a result with an absolute lifetime
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Incremented value</returns>
        [Cache(MillisecondsToExpire = 100)]
        int Expiring(int value);

        /// <summary>
        /// Returns a result in a bounded two-entry cache
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Incremented value</returns>
        [Cache(MaximumEntries = 2)]
        int Bounded(int value);

        /// <summary>
        /// Returns the generic type name for an identical argument value
        /// </summary>
        /// <typeparam name="T">Selected result identity</typeparam>
        /// <param name="value">Shared argument value</param>
        /// <returns>Generic type name</returns>
        [Cache]
        string GenericType<T>(int value);

        /// <summary>
        /// Returns a failed task which must not be cached
        /// </summary>
        /// <param name="value">Failure input</param>
        /// <returns>Failed task</returns>
        [Cache]
        Task<int> FailAsync(int value);

        /// <summary>
        /// Reads a result while respecting cancellation before cache lookup
        /// </summary>
        /// <param name="value">Result input</param>
        /// <param name="cancellationToken">Operation control token</param>
        /// <returns>Incremented value</returns>
        [Cache]
        Task<int> ReadAsync(int value, CancellationToken cancellationToken);

        /// <summary>
        /// Suspends successful completion to exercise concurrent misses
        /// </summary>
        /// <param name="value">Result input</param>
        /// <returns>Result after the target gate opens</returns>
        [Cache]
        Task<int> SlowAsync(int value);
    }
}
