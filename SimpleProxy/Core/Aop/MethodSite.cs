#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Runtime.CompilerServices;
    using System.Linq;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Caches reflection metadata once so invocation hooks do not rediscover methods or attributes
    /// </summary>
    public sealed partial class MethodSite
    {
        private readonly IReadOnlyList<Attribute>[] ParameterAttributes;

        /// <summary>
        /// Initializes contract and implementation metadata for one operation
        /// </summary>
        /// <param name="method">Interface method implemented by the generated wrapper</param>
        /// <param name="targetType">Concrete type receiving the target call</param>
        /// <param name="metadataResolver">Compiler-selected implementation metadata when available</param>
        internal MethodSite(MethodInfo method, Type targetType, Func<MethodInfo, Type, MethodInfo?>? metadataResolver = null)
        {
            this.Method = method;
            this.TargetType = targetType;
            this.TargetMethod = metadataResolver?.Invoke(method, targetType) ?? FindImplementation(method, targetType);
            this.Name = method.Name;
            this.Parameters = Array.AsReadOnly(method.GetParameters());
            this.Attributes = Array.AsReadOnly(MergeAttributes(GetOperationAttributes(this.TargetMethod), GetOperationAttributes(method)));
            var implementationParameters = this.TargetMethod.GetParameters();
            this.ParameterAttributes = new IReadOnlyList<Attribute>[this.Parameters.Count];
            this.CancellationTokenIndex = -1;
            for (var index = 0; index < this.Parameters.Count; index++)
            {
                this.ParameterAttributes[index] = Array.AsReadOnly(MergeAttributes(implementationParameters[index].GetCustomAttributes<Attribute>(), this.Parameters[index].GetCustomAttributes<Attribute>()));

                if (this.Parameters[index].ParameterType == typeof(CancellationToken))
                {
                    this.CancellationTokenIndex = index;
                }
            }

            var returnType = method.ReturnType;
            this.IsAsynchronous = returnType == typeof(Task) || returnType == typeof(ValueTask) || (returnType.IsGenericType && (returnType.GetGenericTypeDefinition() == typeof(Task<>) || returnType.GetGenericTypeDefinition() == typeof(ValueTask<>)));
        }

        /// <summary>
        /// Gets the contract method definition
        /// </summary>
        public MethodInfo Method { get; }

        /// <summary>
        /// Gets the concrete target method definition
        /// </summary>
        // Consumer aspects can inspect the concrete implementation method through this metadata API
        // ReSharper disable once MemberCanBePrivate.Global
        public MethodInfo TargetMethod { get; }

        /// <summary>
        /// Gets the concrete target type
        /// </summary>
        public Type TargetType { get; }

        /// <summary>
        /// Gets the method name
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets cached parameter metadata in declaration order
        /// </summary>
        public IReadOnlyList<ParameterInfo> Parameters { get; }

        /// <summary>
        /// Gets implementation-preferred method attributes in deterministic discovery order
        /// </summary>
        public IReadOnlyList<Attribute> Attributes { get; }

        /// <summary>
        /// Gets whether the operation has a supported task or value-task return type
        /// </summary>
        public bool IsAsynchronous { get; }

        /// <summary>
        /// Gets the cancellation token argument position or minus one when absent
        /// </summary>
        public int CancellationTokenIndex { get; }

        /// <summary>
        /// Finds a cached method attribute without an enumeration allocation
        /// </summary>
        /// <typeparam name="TAttribute">Requested attribute type</typeparam>
        /// <returns>First matching attribute or null</returns>
        public TAttribute? GetAttribute<TAttribute>() where TAttribute : Attribute
        {
            // Keep indexed dispatch and early exits explicit in allocation-sensitive argument and metadata paths
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var index = 0; index < this.Attributes.Count; index++)
            {
                if (this.Attributes[index] is TAttribute attribute)
                {
                    return attribute;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a cached parameter attribute without rediscovering reflection metadata
        /// </summary>
        /// <typeparam name="TAttribute">Requested attribute type</typeparam>
        /// <param name="parameterIndex">Zero-based parameter position</param>
        /// <returns>First matching attribute or null</returns>
        public TAttribute? GetParameterAttribute<TAttribute>(int parameterIndex) where TAttribute : Attribute
        {
            var attributes = this.ParameterAttributes[parameterIndex];
            // Keep indexed dispatch and early exits explicit in allocation-sensitive argument and metadata paths
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var index = 0; index < attributes.Count; index++)
            {
                if (attributes[index] is TAttribute attribute)
                {
                    return attribute;
                }
            }

            return null;
        }

        /// <summary>
        /// Resolves explicit and inherited implementations through their declared interface map
        /// </summary>
        /// <param name="method">Interface operation definition</param>
        /// <param name="targetType">Concrete target type</param>
        /// <returns>Matching concrete or default-interface implementation</returns>
        [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Generated contract lookup roots preserve all interface methods; native execution uses compiler-selected target mappings instead")]
        private static MethodInfo FindImplementation(MethodInfo method, Type targetType)
        {
            if (!RuntimeFeature.IsDynamicCodeSupported)
            {
                throw new NotSupportedException("The target implementation must be visible to the source generator for Native AOT metadata binding");
            }

            var map = targetType.GetInterfaceMap(method.DeclaringType!);
            var definition = method.IsGenericMethod ? method.GetGenericMethodDefinition() : method;
            for (var index = 0; index < map.InterfaceMethods.Length; index++)
            {
                var candidate = map.InterfaceMethods[index];
                candidate = candidate.IsGenericMethod ? candidate.GetGenericMethodDefinition() : candidate;

                if (candidate == definition)
                {
                    return map.TargetMethods[index];
                }
            }

            throw new InvalidOperationException("The target does not implement the generated interface operation");
        }

        /// <summary>
        /// Includes property and event annotations on their generated accessor boundaries
        /// </summary>
        /// <param name="method">Target or contract operation</param>
        /// <returns>Direct method annotations followed by associated member annotations</returns>
        [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Generated metadata dependencies preserve the public and private properties and events of every resolved declaring type")]
        private static IEnumerable<Attribute> GetOperationAttributes(MethodInfo method)
        {
            var direct = method.GetCustomAttributes<Attribute>(true);

            if (!method.IsSpecialName || method.DeclaringType == null)
            {
                return direct;
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var property in method.DeclaringType.GetProperties(flags))
            {
                if (property.GetMethod == method || property.SetMethod == method)
                {
                    return direct.Concat(property.GetCustomAttributes<Attribute>(true));
                }
            }

            foreach (var eventInfo in method.DeclaringType.GetEvents(flags))
            {
                if (eventInfo.AddMethod == method || eventInfo.RemoveMethod == method)
                {
                    return direct.Concat(eventInfo.GetCustomAttributes<Attribute>(true));
                }
            }

            return direct;
        }

        /// <summary>
        /// Gives implementation attributes precedence over same-typed interface declarations
        /// </summary>
        /// <param name="implementation">Implementation attribute instances</param>
        /// <param name="contract">Contract attribute instances</param>
        /// <returns>Implementation-preferred annotations preserving allowed repeated declarations</returns>
        private static Attribute[] MergeAttributes(IEnumerable<Attribute> implementation, IEnumerable<Attribute> contract)
        {
            var preferred = implementation.ToArray();
            var types = new HashSet<Type>(preferred.Select(attribute => attribute.GetType()));
            return preferred.Concat(contract.Where(attribute => !types.Contains(attribute.GetType()))).GroupBy(attribute => attribute.GetType()).SelectMany(group => group.Key.GetCustomAttribute<AttributeUsageAttribute>(true)?.AllowMultiple == true ? group : group.Take(1)).ToArray();
        }
    }
}
