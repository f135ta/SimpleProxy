namespace SimpleProxy.Tests.Aop
{
    using System.Threading.Tasks;

    /// <summary>
    /// Exercises proxy boundaries and target failures before a task can be returned
    /// </summary>
    internal interface IBoundaryContract
    {
        /// <summary>
        /// Calls another method directly within the target
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Inner target result</returns>
        int Outer(int value);

        /// <summary>
        /// Increments a target number
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Incremented number</returns>
        int Inner(int value);

        /// <summary>
        /// Throws synchronously before producing a task
        /// </summary>
        /// <returns>No task is produced by the target</returns>
        Task<int> ThrowBeforeTaskAsync();
    }
}
