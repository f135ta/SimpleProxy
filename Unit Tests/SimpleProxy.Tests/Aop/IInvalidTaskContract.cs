namespace SimpleProxy.Tests.Aop
{
    using System.Threading.Tasks;

    /// <summary>
    /// Exposes malformed task results for lifecycle failure checks
    /// </summary>
    public interface IInvalidTaskContract
    {
        /// <summary>
        /// Returns an invalid null task without a logical result
        /// </summary>
        /// <returns>Invalid target task</returns>
        Task RunAsync();

        /// <summary>
        /// Returns an invalid null task with a logical result
        /// </summary>
        /// <returns>Invalid target task</returns>
        Task<int> ReadAsync();
    }
}
