#nullable enable
namespace SimpleProxy.Core.Aop
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    using System.Linq;
    using System.Reflection;

    /// <summary>
    /// Resolves compiler-selected metadata without runtime interface maps or generic type construction
    /// </summary>
    public sealed partial class MethodSite
    {
        /// <summary>
        /// Resolves an exact member whose declaring type is preserved by generated dependency roots
        /// </summary>
        /// <param name="targetType">Closed target or declaring interface type</param>
        /// <param name="declaringTypeName">Metadata name of the declaring type definition</param>
        /// <param name="methodName">Compiler-selected implementation metadata name</param>
        /// <param name="genericArgumentCount">Number of method type parameters</param>
        /// <param name="parameterTypes">Stable parameter identities emitted by the compiler</param>
        /// <returns>Preserved method on the closed declaring type</returns>
        /// <exception cref="MissingMethodException">Generated metadata does not match the target assembly</exception>
        [RequiresUnreferencedCode("Use generated metadata roots to preserve the supplied declaring type members")]
        public static MethodInfo FindGeneratedMethod(Type targetType, string declaringTypeName, string methodName, int genericArgumentCount, string[] parameterTypes)
        {
            Type? declaringType = targetType;

            while (declaringType != null && MetadataTypeName(declaringType) != declaringTypeName)
            {
                declaringType = declaringType.BaseType;
            }

            declaringType ??= targetType.GetInterfaces().FirstOrDefault(type => MetadataTypeName(type) == declaringTypeName);

            if (declaringType == null)
            {
                throw new MissingMethodException("The generated implementation declaring type is not present in the target hierarchy");
            }

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            foreach (var candidate in declaringType.GetMethods(flags))
            {
                if (candidate.Name != methodName || candidate.GetGenericArguments().Length != genericArgumentCount)
                {
                    continue;
                }

                var parameters = candidate.GetParameters();

                if (parameters.Length != parameterTypes.Length)
                {
                    continue;
                }

                var matches = true;
                for (var index = 0; index < parameters.Length; index++)
                {
                    if (MetadataTypeIdentity(parameters[index].ParameterType) != parameterTypes[index])
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                {
                    return candidate;
                }
            }

            throw new MissingMethodException("Generated proxy metadata no longer matches the target assembly");
        }

        /// <summary>
        /// Removes construction arguments while preserving nested metadata type names
        /// </summary>
        /// <param name="type">Closed or non-generic type</param>
        /// <returns>Definition name used by the source generator</returns>
        private static string MetadataTypeName(Type type) => (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName!;

        /// <summary>
        /// Compares open method parameters structurally without constructing reflected generic types
        /// </summary>
        /// <param name="type">Reflected parameter component</param>
        /// <returns>Stable identity independent of method parameter names</returns>
        private static string MetadataTypeIdentity(Type type)
        {
            if (type.IsByRef)
            {
                return MetadataTypeIdentity(type.GetElementType()!) + "&";
            }

            if (type.IsArray)
            {
                return MetadataTypeIdentity(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            }

            if (type.IsGenericParameter)
            {
                return (type.DeclaringMethod == null ? "!" : "!!") + type.GenericParameterPosition.ToString(CultureInfo.InvariantCulture);
            }

            return type.IsGenericType ? MetadataTypeName(type) + "<" + string.Join(",", type.GetGenericArguments().Select(MetadataTypeIdentity)) + ">" : type.FullName!;
        }
    }
}
