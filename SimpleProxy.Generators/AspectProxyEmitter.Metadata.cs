namespace SimpleProxy.Generators
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Microsoft.CodeAnalysis;

    /// <summary>
    /// Emits rooted contract metadata and compiler-resolved implementation mappings for native deployment
    /// </summary>
    internal static partial class AspectProxyEmitter
    {
        private const string MetadataMembers = "global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicMethods | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.NonPublicMethods | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicProperties | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.NonPublicProperties | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicEvents | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.NonPublicEvents | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.Interfaces";

        /// <summary>
        /// Emits stable signature lookup without reflected generic type construction
        /// </summary>
        /// <param name="code">Source receiving contract metadata</param>
        /// <param name="method">Declared operation</param>
        /// <param name="index">Operation identifier</param>
        private static void EmitMetadata(StringBuilder code, IMethodSymbol method, int index)
        {
            code.AppendLine($"        internal static readonly global::System.Reflection.MethodInfo Method{index} = Find{index}();");
            EmitDependency(code, method.ContainingType);
            EmitLookupSuppression(code);
            code.AppendLine($"        private static global::System.Reflection.MethodInfo Find{index}() => {MetadataLookup(method, $"typeof({RuntimeType(method.ContainingType)})")};");

            if (method.TypeParameters.Length != 0)
            {
                code.AppendLine($"        internal static class Closed{index}{Generic(method)} {Constraints(method)}").AppendLine("        {");
                code.AppendLine("            internal static readonly global::System.Reflection.MethodInfo Method = Close();");
                code.AppendLine("            [global::System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(\"AOT\", \"IL3050\", Justification = \"The generated operation statically invokes this exact generic method and roots its native instantiation\")]");
                code.AppendLine("            [global::System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(\"Trimming\", \"IL2060\", Justification = \"The rooted method definition and statically constrained operation use the same type arguments\")]");
                code.AppendLine($"            private static global::System.Reflection.MethodInfo Close() => Method{index}.MakeGenericMethod(new global::System.Type[] {{ {string.Join(", ", method.TypeParameters.Select(parameter => "typeof(@" + parameter.Name + ")"))} }});");
                code.AppendLine("        }");
            }
        }

        /// <summary>
        /// Emits per-contract target mappings resolved by the C# compiler instead of runtime interface maps
        /// </summary>
        /// <param name="code">Source receiving implementation metadata</param>
        /// <param name="contract">Closed proxied interface</param>
        /// <param name="methods">Operations in generated dispatch order</param>
        /// <param name="consumerAssembly">Assembly containing proxy creation sites</param>
        private static void EmitImplementationMetadata(StringBuilder code, INamedTypeSymbol contract, IMethodSymbol[] methods, IAssemblySymbol consumerAssembly)
        {
            var implementations = FindImplementations(contract, consumerAssembly).OrderBy(MetadataName, StringComparer.Ordinal).ToArray();
            var roots = new HashSet<string>(StringComparer.Ordinal);
            foreach (var implementation in implementations)
            {
                AddDependency(code, implementation, roots);
                foreach (var method in methods)
                {
                    var resolved = ResolveImplementation(implementation, method);

                    if (resolved != null)
                    {
                        AddDependency(code, resolved.ContainingType, roots);
                    }
                }
            }

            EmitLookupSuppression(code);
            code.AppendLine("        internal static global::System.Reflection.MethodInfo? FindImplementation(global::System.Reflection.MethodInfo method, global::System.Type targetType)").AppendLine("        {");
            code.AppendLine("            var definition = targetType.IsGenericType ? targetType.GetGenericTypeDefinition() : targetType;");
            foreach (var implementation in implementations)
            {
                code.AppendLine($"            if (definition.FullName == {Quote(MetadataName(implementation))} && definition.Assembly.GetName().Name == {Quote(implementation.ContainingAssembly.Name)})").AppendLine("            {");
                for (var index = 0; index < methods.Length; index++)
                {
                    var resolved = ResolveImplementation(implementation, methods[index]);

                    if (resolved != null)
                    {
                        code.AppendLine($"                if (method == Method{index}) return {MetadataLookup(resolved, "targetType")};");
                    }
                }

                code.AppendLine("            }");
            }

            code.AppendLine("            return null;").AppendLine("        }");
        }

        /// <summary>
        /// Preserves each declaring type once even when several operations share it
        /// </summary>
        /// <param name="code">Source receiving a dependency annotation</param>
        /// <param name="type">Declaring type whose members are reflected</param>
        /// <param name="roots">Previously emitted type identities</param>
        private static void AddDependency(StringBuilder code, INamedTypeSymbol type, HashSet<string> roots)
        {
            if (roots.Add(type.ContainingAssembly.Name + ":" + MetadataName(type)))
            {
                EmitDependency(code, type);
            }
        }

        /// <summary>
        /// Roots public and explicit implementation metadata without requiring access to private nested source types
        /// </summary>
        /// <param name="code">Source receiving a dependency annotation</param>
        /// <param name="type">Exact compiler-known declaring type</param>
        private static void EmitDependency(StringBuilder code, INamedTypeSymbol type) => code.AppendLine($"        [global::System.Diagnostics.CodeAnalysis.DynamicDependency({MetadataMembers}, {Quote(MetadataName(type).Replace('+', '.'))}, {Quote(type.ContainingAssembly.Name)})]");

        /// <summary>
        /// Documents the generated dependency roots at the narrow reflection lookup call site
        /// </summary>
        /// <param name="code">Source receiving the lookup annotation</param>
        private static void EmitLookupSuppression(StringBuilder code) => code.AppendLine("        [global::System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(\"Trimming\", \"IL2026\", Justification = \"Every matching declaring type is preserved by the generated DynamicDependency annotations on this lookup\")]");

        /// <summary>
        /// Formats a rooted method lookup using compiler-selected names and structural parameter identities
        /// </summary>
        /// <param name="method">Exact contract or implementation operation</param>
        /// <param name="targetExpression">Closed type from which its declaring type can be resolved</param>
        /// <returns>Generated lookup expression</returns>
        private static string MetadataLookup(IMethodSymbol method, string targetExpression) => $"{Core}MethodSite.FindGeneratedMethod({targetExpression}, {Quote(MetadataName(method.ContainingType))}, {Quote(method.MetadataName)}, {method.TypeParameters.Length}, new string[] {{ {string.Join(", ", method.Parameters.Select(parameter => Quote(MetadataIdentity(parameter.Type) + (parameter.RefKind == RefKind.None ? string.Empty : "&"))))} }})";

        /// <summary>
        /// Uses metadata definition names so nested and constructed targets match without loading types by name
        /// </summary>
        /// <param name="type">Named source or referenced type</param>
        /// <returns>Namespace and nested metadata name</returns>
        private static string MetadataName(INamedTypeSymbol type) => type.ContainingType != null ? MetadataName(type.ContainingType) + "+" + type.MetadataName : (type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString() + ".") + type.MetadataName;

        /// <summary>
        /// Produces the same open-method signature identity as the runtime lookup without MakeGenericType
        /// </summary>
        /// <param name="type">Declared parameter component</param>
        /// <returns>Stable signature component</returns>
        private static string MetadataIdentity(ITypeSymbol type)
        {
            if (type is ITypeParameterSymbol parameter)
            {
                return (parameter.TypeParameterKind == TypeParameterKind.Method ? "!!" : "!") + parameter.Ordinal.ToString(CultureInfo.InvariantCulture);
            }

            if (type is IArrayTypeSymbol array)
            {
                return MetadataIdentity(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]";
            }

            if (type is INamedTypeSymbol named)
            {
                named = named.TupleUnderlyingType ?? named;
                var arguments = AllTypeArguments(named).ToArray();
                return MetadataName(named) + (arguments.Length == 0 ? string.Empty : "<" + string.Join(",", arguments.Select(MetadataIdentity)) + ">");
            }

            return "System.Object";
        }

        /// <summary>
        /// Escapes metadata names as C# string literals
        /// </summary>
        /// <param name="value">Metadata or assembly name</param>
        /// <returns>Quoted source literal</returns>
        private static string Quote(string value) => Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(value, true);

        /// <summary>
        /// Enumerates implementations visible to the consumer compilation, including private nested targets
        /// </summary>
        /// <param name="contract">Closed contract being generated</param>
        /// <param name="consumerAssembly">Assembly receiving generated code</param>
        /// <returns>Closed or contract-independent implementation definitions</returns>
        private static IEnumerable<INamedTypeSymbol> FindImplementations(INamedTypeSymbol contract, IAssemblySymbol consumerAssembly)
        {
            var assemblies = new[] { consumerAssembly }.Concat(consumerAssembly.Modules.SelectMany(module => module.ReferencedAssemblySymbols)).Distinct(SymbolEqualityComparer.Default).OfType<IAssemblySymbol>();
            foreach (var assembly in assemblies)
            {
                if (!SymbolEqualityComparer.Default.Equals(assembly, consumerAssembly) && (SymbolEqualityComparer.Default.Equals(contract.ContainingAssembly, consumerAssembly) || !ReferencesAssembly(assembly, contract.ContainingAssembly, new HashSet<IAssemblySymbol>(SymbolEqualityComparer.Default))))
                {
                    continue;
                }

                foreach (var candidate in DeclaredTypes(assembly.GlobalNamespace))
                {
                    if ((candidate.TypeKind != TypeKind.Class && candidate.TypeKind != TypeKind.Struct) || candidate.IsRefLikeType || candidate.IsStatic || candidate.IsAbstract)
                    {
                        continue;
                    }

                    foreach (var implemented in candidate.AllInterfaces)
                    {
                        var bindings = new Dictionary<ITypeParameterSymbol, ITypeSymbol>(SymbolEqualityComparer.Default);

                        if (BindType(implemented, contract, bindings))
                        {
                            yield return CloseType(candidate, bindings);
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Limits metadata scanning to assemblies capable of implementing the selected contract
        /// </summary>
        /// <param name="assembly">Candidate implementation assembly</param>
        /// <param name="contractAssembly">Assembly declaring the contract</param>
        /// <param name="visited">Cycle guard for framework reference graphs</param>
        /// <returns>Whether the contract assembly is reachable</returns>
        private static bool ReferencesAssembly(IAssemblySymbol assembly, IAssemblySymbol contractAssembly, HashSet<IAssemblySymbol> visited)
        {
            if (SymbolEqualityComparer.Default.Equals(assembly, contractAssembly))
            {
                return true;
            }

            return visited.Add(assembly) && assembly.Modules.SelectMany(module => module.ReferencedAssemblySymbols).Any(reference => ReferencesAssembly(reference, contractAssembly, visited));
        }

        /// <summary>
        /// Walks source and referenced namespaces without requiring generated code to access nested declarations
        /// </summary>
        /// <param name="container">Namespace or containing type</param>
        /// <returns>All declared named types</returns>
        private static IEnumerable<INamedTypeSymbol> DeclaredTypes(INamespaceOrTypeSymbol container)
        {
            foreach (var type in container.GetTypeMembers())
            {
                yield return type;
                foreach (var nested in DeclaredTypes(type))
                {
                    yield return nested;
                }
            }

            if (container is INamespaceSymbol space)
            {
                foreach (var child in space.GetNamespaceMembers())
                {
                    foreach (var type in DeclaredTypes(child))
                    {
                        yield return type;
                    }
                }
            }
        }

        /// <summary>
        /// Infers implementation type arguments from an implemented closed contract
        /// </summary>
        /// <param name="pattern">Interface declared by an implementation definition</param>
        /// <param name="actual">Closed generated contract</param>
        /// <param name="bindings">Implementation type parameter substitutions</param>
        /// <returns>Whether the declaration can implement the selected contract</returns>
        private static bool BindType(ITypeSymbol pattern, ITypeSymbol actual, Dictionary<ITypeParameterSymbol, ITypeSymbol> bindings)
        {
            if (pattern is ITypeParameterSymbol parameter)
            {
                if (bindings.TryGetValue(parameter, out var existing))
                {
                    return SymbolEqualityComparer.Default.Equals(existing, actual);
                }

                bindings.Add(parameter, actual);
                return true;
            }

            if (pattern is IArrayTypeSymbol array && actual is IArrayTypeSymbol otherArray)
            {
                return array.Rank == otherArray.Rank && BindType(array.ElementType, otherArray.ElementType, bindings);
            }

            if (pattern is INamedTypeSymbol named && actual is INamedTypeSymbol other && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, other.OriginalDefinition))
            {
                var expected = AllTypeArguments(named).ToArray();
                var supplied = AllTypeArguments(other).ToArray();
                return expected.Length == supplied.Length && expected.Zip(supplied, (left, right) => BindType(left, right, bindings)).All(matches => matches);
            }

            return SymbolEqualityComparer.Default.Equals(pattern, actual);
        }

        /// <summary>
        /// Applies inferred generic arguments while retaining private and nested declaring types
        /// </summary>
        /// <param name="type">Implementation definition</param>
        /// <param name="bindings">Inferred interface substitutions</param>
        /// <returns>Constructed implementation or an unchanged contract-independent definition</returns>
        private static INamedTypeSymbol CloseType(INamedTypeSymbol type, Dictionary<ITypeParameterSymbol, ITypeSymbol> bindings)
        {
            var containing = type.ContainingType == null ? null : CloseType(type.ContainingType, bindings);
            var definition = containing == null ? type : containing.GetTypeMembers(type.Name, type.Arity).Single();
            return definition.Arity == 0 ? definition : definition.Construct(type.TypeParameters.Select(parameter => bindings.TryGetValue(parameter, out var value) ? value : parameter).ToArray());
        }

        /// <summary>
        /// Resolves ordinary and accessor implementations while honoring the most-derived virtual override
        /// </summary>
        /// <param name="target">Concrete implementation type</param>
        /// <param name="method">Contract operation</param>
        /// <returns>Compiler-selected implementation or null for an unavailable mapping</returns>
        private static IMethodSymbol? ResolveImplementation(INamedTypeSymbol target, IMethodSymbol method)
        {
            var implementation = target.FindImplementationForInterfaceMember(method) as IMethodSymbol;

            if (implementation == null && method.AssociatedSymbol is IPropertySymbol property && target.FindImplementationForInterfaceMember(property) is IPropertySymbol targetProperty)
            {
                implementation = method.MethodKind == MethodKind.PropertyGet ? targetProperty.GetMethod : targetProperty.SetMethod;
            }

            if (implementation == null && method.AssociatedSymbol is IEventSymbol eventSymbol && target.FindImplementationForInterfaceMember(eventSymbol) is IEventSymbol targetEvent)
            {
                implementation = method.MethodKind == MethodKind.EventAdd ? targetEvent.AddMethod : targetEvent.RemoveMethod;
            }

            for (var type = target; type != null && implementation != null; type = type.BaseType)
            {
                foreach (var candidate in type.GetMembers().OfType<IMethodSymbol>())
                {
                    for (var overridden = candidate.OverriddenMethod; overridden != null; overridden = overridden.OverriddenMethod)
                    {
                        if (SymbolEqualityComparer.Default.Equals(overridden.OriginalDefinition, implementation.OriginalDefinition))
                        {
                            return candidate;
                        }
                    }
                }
            }

            return implementation;
        }
    }
}
