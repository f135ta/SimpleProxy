namespace PackageConsumer
{
    using SimpleProxy.Core.Aop;

    /// <summary>
    /// Replaces logical integer results across synchronous and asynchronous boundaries
    /// </summary>
    internal sealed class DoubleAspect : MethodAspect
    {
        /// <inheritdoc/>
        public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            var value = ArgumentValue.Cast<TResult, int>(invocation.Result);
            invocation.Result = ArgumentValue.Cast<int, TResult>(value * 2);
        }
    }
}
