namespace SimpleProxy.Tests.Generation
{
    /// <summary>
    /// Exercises actionable errors when no concrete generation root exists
    /// </summary>
    internal interface IMissingAopContract
    {
        /// <summary>
        /// Completes an operation
        /// </summary>
        void Execute();
    }
}
