namespace SimpleProxy.Tests.Plans
{
    using Aop;
    using Core.Generation;

    /// <summary>
    /// Exercises independent layouts sharing an inherited contract operation
    /// </summary>
    [GenerateProxy("CompactSubsetProxy")]
    public interface ICompactPlanSubset
    {
        /// <summary>
        /// Returns an annotated synchronous value
        /// </summary>
        /// <param name="value">Supplied value</param>
        /// <returns>Supplied value before aspect transformation</returns>
        [AopOffset(1)]
        int First(int value);
    }
}
