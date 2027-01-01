namespace SimpleProxy.Tests.Aop
{
    /// <summary>
    /// Identifies asynchronous return shapes in lifecycle regression scenarios
    /// </summary>
    public enum AsyncReturnShape
    {
        Task,
        Value,
        VoidTask,
        VoidValue
    }
}
