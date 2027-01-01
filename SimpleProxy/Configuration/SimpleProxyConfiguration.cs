namespace SimpleProxy.Configuration
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using Core.Aop;
    using Core.Contracts;

    /// <summary>
    /// Selects reusable aspects and execution ordering for generated proxies
    /// </summary>
    public sealed partial class SimpleProxyConfiguration
    {
        /// <summary>
        /// Initializes parameter contracts ahead of application aspect selection
        /// </summary>
        public SimpleProxyConfiguration()
        {
            this.AddGlobalAspect<ParameterContractAspect>(ParameterContractAspect.AppliesTo, int.MinValue);
        }

        /// <summary>
        /// Maps an interception attribute to a typed aspect
        /// </summary>
        /// <typeparam name="TAttribute">Annotation selecting the aspect</typeparam>
        /// <typeparam name="TInterceptor">Typed aspect implementation</typeparam>
        /// <returns>The current configuration</returns>
        public SimpleProxyConfiguration AddInterceptor<TAttribute, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TInterceptor>() where TAttribute : Attribute where TInterceptor : MethodAspect => this.AddAspect<TAttribute, TInterceptor>();
    }
}
