namespace SimpleProxy.Core.Aop
{
    /// <summary>
    /// Identifies the lifecycle stage currently running for an intercepted operation
    /// </summary>
    public enum InvocationStage : byte
    {
        Before,
        Target,
        After,
        Exception,
        Finally
    }
}
