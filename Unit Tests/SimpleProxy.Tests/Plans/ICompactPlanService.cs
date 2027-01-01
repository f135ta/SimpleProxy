namespace SimpleProxy.Tests.Plans
{
    using Aop;
    using System.Threading.Tasks;
    using Core.Generation;

    /// <summary>
    /// Mixes inherited, unannotated and asynchronous operations in one compact layout
    /// </summary>
    [GenerateProxy("CompactServiceProxy")]
    public interface ICompactPlanService : ICompactPlanSubset
    {
        /// <summary>
        /// Returns an unannotated synchronous value
        /// </summary>
        /// <param name="value">Supplied value</param>
        /// <returns>Supplied value before global aspects</returns>
        int Second(int value);

        /// <summary>
        /// Returns an annotated completed task
        /// </summary>
        /// <param name="value">Supplied value</param>
        /// <returns>Supplied value before aspect transformation</returns>
        [AopOffset(2)]
        Task<int> ThirdAsync(int value);

        /// <summary>
        /// Returns an unannotated inline value task
        /// </summary>
        /// <param name="value">Supplied value</param>
        /// <returns>Supplied value before global aspects</returns>
        ValueTask<int> FourthAsync(int value);
    }
}
