namespace SimpleProxy.Core.Contracts
{
    using System;
    using Aop;

    /// <summary>
    /// Enforces cached parameter contracts before application aspects and target execution
    /// </summary>
    internal sealed class ParameterContractAspect : MethodAspect
    {
        /// <summary>
        /// Selects only operations declaring built-in contracts
        /// </summary>
        /// <param name="site">Cached operation metadata</param>
        /// <returns>Whether the operation declares supported parameter contracts</returns>
        internal static bool AppliesTo(MethodSite site)
        {
            for (var index = 0; index < site.Parameters.Count; index++)
            {
                if (site.GetParameterAttribute<NotNullAttribute>(index) != null || site.GetParameterAttribute<NotEmptyAttribute>(index) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public override void Validate(MethodSite site)
        {
            for (var index = 0; index < site.Parameters.Count; index++)
            {
                var parameter = site.Parameters[index];
                var type = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType()! : parameter.ParameterType;

                if (site.GetParameterAttribute<NotEmptyAttribute>(index) != null && type != typeof(string))
                {
                    throw new InvalidOperationException("NotEmptyAttribute supports string parameters only");
                }

                if (parameter.IsOut && (site.GetParameterAttribute<NotNullAttribute>(index) != null || site.GetParameterAttribute<NotEmptyAttribute>(index) != null))
                {
                    throw new InvalidOperationException("Input parameter contracts cannot be applied to out parameters");
                }
            }
        }

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            for (var index = 0; index < invocation.Site.Parameters.Count; index++)
            {
                var notNull = invocation.GetAttributeFromParameter<NotNullAttribute>(index) != null;
                var notEmpty = invocation.GetAttributeFromParameter<NotEmptyAttribute>(index) != null;

                if ((notNull || notEmpty) && invocation.IsParameterNull(index))
                {
                    throw new ArgumentNullException(invocation.Site.Parameters[index].Name);
                }

                if (notEmpty && invocation.GetParameterValue<string>(index).Length == 0)
                {
                    throw new ArgumentException("Parameter must not be empty", invocation.Site.Parameters[index].Name);
                }
            }
        }
    }
}
