namespace SimpleProxy.Core.Aop
{
    /// <summary>
    /// Selects whether successful completion unwinds or follows entry order
    /// </summary>
    public enum AspectOrder
    {
        /// <summary>
        /// Unwinds successful completion in reverse entry order
        /// </summary>
        Nested,

        /// <summary>
        /// Runs successful completion in the same order as entry
        /// </summary>
        Sequential
    }
}
