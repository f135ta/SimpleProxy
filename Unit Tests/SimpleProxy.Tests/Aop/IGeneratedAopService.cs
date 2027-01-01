#nullable enable

namespace SimpleProxy.Tests.Aop
{
    using System.Threading;
    using System.Threading.Tasks;
    using Core.Generation;

    /// <summary>
    /// Exercises generated synchronous and asynchronous aspect boundaries
    /// </summary>
    [GenerateProxy("LifecycleProxy")]
    public interface IGeneratedAopService
    {
        /// <summary>
        /// Returns the supplied number through a synchronous boundary
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Unchanged input number</returns>
        [AopOffset(7)]
        int Echo(int value);

        /// <summary>
        /// Declares contract metadata that an implementation can override
        /// </summary>
        /// <param name="value">Annotated argument</param>
        /// <returns>Input number</returns>
        [AopOffset(2)]
        int Annotated([AopOffset(4)] int value);

        /// <summary>
        /// Completes an operation with no result
        /// </summary>
        /// <param name="value">Input number</param>
        void Execute(int value);

        /// <summary>
        /// Returns a cached completed task
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Cached target task</returns>
        Task<int> CompletedAsync(int value);

        /// <summary>
        /// Returns an inline value task
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Input number</returns>
        ValueTask<int> InlineAsync(int value);

        /// <summary>
        /// Returns a controllable incomplete task
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Externally completed operation</returns>
        Task<int> PendingAsync(int value);

        /// <summary>
        /// Returns a controllable incomplete value task
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Externally completed operation</returns>
        ValueTask<int> PendingValueAsync(int value);

        /// <summary>
        /// Returns a controllable task with no result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Externally completed operation</returns>
        Task RunAsync(int value);

        /// <summary>
        /// Returns a controllable value task with no result
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Externally completed operation</returns>
        ValueTask RunValueAsync(int value);

        /// <summary>
        /// Throws a known target failure
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>No result unless an aspect recovers</returns>
        int Fail(int value);

        /// <summary>
        /// Returns a canceled target task
        /// </summary>
        /// <param name="cancellationToken">Canceled operation token</param>
        /// <returns>Canceled task</returns>
        Task<int> CancelAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Returns a value task whose source rejects repeated consumption
        /// </summary>
        /// <returns>Single-consumption result</returns>
        ValueTask<int> ReadOnceAsync();
    }
}
