namespace SimpleProxy.Generators
{
    using Microsoft.CodeAnalysis;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Emits typed interface implementations with complete aspect lifecycles
    /// </summary>
    internal static partial class AspectProxyEmitter
    {
        private const string Core = "global::SimpleProxy.Core.Aop.";
        private const string NoResult = "global::SimpleProxy.Core.Generation.NoResult";
        private const string Target = "__SimpleProxyTarget";
        private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);
        private static readonly SymbolDisplayFormat RuntimeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.ExpandNullable | SymbolDisplayMiscellaneousOptions.ExpandValueTuple);

        /// <summary>
        /// Rejects boundary shapes that typed invocation storage cannot represent
        /// </summary>
        /// <param name="contract">Selected interface</param>
        /// <returns>Diagnostic explanation or null for supported contracts</returns>
        internal static string? Validate(INamedTypeSymbol contract)
        {
            if (contract.TypeKind != TypeKind.Interface)
            {
                return "Proxy contracts must be interfaces";
            }

            if (!IsAccessibleType(contract))
            {
                return "The contract and its type arguments must be accessible from assembly-level generated code";
            }

            for (var containing = contract; containing != null; containing = containing.ContainingType)
            {
                if (containing.DeclaredAccessibility != Accessibility.Public && containing.DeclaredAccessibility != Accessibility.Internal)
                {
                    return "Generated proxy contracts must be accessible from assembly-level code; use a public or internal interface and containing types";
                }
            }

            if (contract.AllInterfaces.Concat(new[] { contract }).SelectMany(type => type.GetMembers()).OfType<IPropertySymbol>().Any(property => property.SetMethod?.IsInitOnly == true))
            {
                return "Init-only interface setters cannot be forwarded to an already constructed proxy target";
            }

            if (contract.AllInterfaces.Concat(new[] { contract }).SelectMany(type => type.GetMembers()).Any(member => member.IsStatic && member.IsAbstract))
            {
                return "Static abstract interface members cannot be intercepted by an instance proxy";
            }

            if (contract.AllInterfaces.Concat(new[] { contract }).SelectMany(type => type.GetMembers()).Any(member => !member.IsStatic && member.IsAbstract && member.DeclaredAccessibility != Accessibility.Public))
            {
                return "Non-public abstract interface members cannot be implemented by an assembly-level generated proxy";
            }

            foreach (var method in Operations(contract))
            {
                if (method.Parameters.Any(parameter => parameter.Name.StartsWith("__simpleProxy", StringComparison.OrdinalIgnoreCase)))
                {
                    return "Operation parameters cannot use the reserved __simpleProxy name prefix";
                }

                if (method.ReturnsByRef || method.ReturnsByRefReadonly || UnsupportedType(method.ReturnType) || method.Parameters.Any(parameter => UnsupportedType(parameter.Type)))
                {
                    return "Ref returns, pointers, function pointers and ref-like values cannot be stored in an aspect invocation";
                }

                if (method.TypeParameters.Any(parameter => parameter.AllowsRefLikeType || parameter.Name.StartsWith("__SimpleProxy", StringComparison.Ordinal)))
                {
                    return "Generic parameters permitting ref-like values or using reserved generated names cannot be intercepted";
                }

                if (IsAsync(method) && method.Parameters.Any(parameter => parameter.RefKind != RefKind.None))
                {
                    return "Task and ValueTask operations cannot expose ref, out or in parameters across an awaited aspect lifecycle";
                }
            }

            return null;
        }

        /// <summary>
        /// Rejects closed roots whose private type arguments cannot be named by generated assembly-level code
        /// </summary>
        /// <param name="type">Contract or nested type argument</param>
        /// <returns>Whether the type can be referenced by the generated implementation</returns>
        private static bool IsAccessibleType(ITypeSymbol type)
        {
            return type switch
            {
                IArrayTypeSymbol array => IsAccessibleType(array.ElementType),
                INamedTypeSymbol named => named.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal && (named.ContainingType == null || IsAccessibleType(named.ContainingType)) && named.TypeArguments.All(IsAccessibleType),
                _ => true
            };
        }

        /// <summary>
        /// Creates typed operation implementations and cold metadata bindings
        /// </summary>
        /// <param name="contract">Validated interface contract</param>
        /// <param name="name">Requested proxy name</param>
        /// <param name="consumerAssembly">Assembly receiving generated metadata mappings</param>
        /// <returns>Generated C# implementation</returns>
        internal static string Create(INamedTypeSymbol contract, string name, IAssemblySymbol consumerAssembly)
        {
            var methods = Operations(contract);
            var namespaceName = contract.ContainingNamespace.IsGlobalNamespace ? null : contract.ContainingNamespace.ToDisplayString();
            var code = new StringBuilder("// <auto-generated/>\n#nullable enable\n");

            if (namespaceName != null)
            {
                code.AppendLine("namespace " + namespaceName).AppendLine("{");
            }

            code.AppendLine($"    internal static class {name}AspectSites").AppendLine("    {");
            for (var index = 0; index < methods.Length; index++)
            {
                EmitMetadata(code, methods[index], index);
            }

            code.AppendLine($"        internal static readonly global::System.Reflection.MethodInfo[] Methods = new global::System.Reflection.MethodInfo[] {{ {string.Join(", ", Enumerable.Range(0, methods.Length).Select(index => "Method" + index))} }};");
            EmitImplementationMetadata(code, contract, methods, consumerAssembly);
            code.AppendLine("    }");
            code.AppendLine($"    internal class {name}Implementation<{Target}> : {Core}AspectScope, {TypeName(contract)} where {Target} : class, {TypeName(contract)}").AppendLine("    {");
            code.AppendLine($"        private readonly {Target} Target;");
            code.AppendLine($"        internal {name}Implementation({Target} target, global::System.IServiceProvider services, global::SimpleProxy.Configuration.SimpleProxyConfiguration configuration, {Core}Interfaces.IProxyOwnership? ownership = null) : base(services, ownership)").AppendLine("        {");
            code.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(target);").AppendLine("            this.Target = target;");
            code.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(configuration);").AppendLine("            var __simpleProxyTargetType = target.GetType();");
            code.AppendLine($"            this.Initialize({name}AspectSites.Methods, __simpleProxyTargetType, configuration, global::SimpleProxy.Core.Generation.GeneratedProxyRegistry<{TypeName(contract)}>.FindImplementation);");

            code.AppendLine("        }");
            var lifetimeInterfaces = contract.AllInterfaces.Concat(new[] { contract }).Select(type => type.ToDisplayString()).ToArray();

            if (lifetimeInterfaces.Contains("System.IDisposable"))
            {
                code.AppendLine("        void global::System.IDisposable.Dispose() => this.Dispose();");
            }

            if (lifetimeInterfaces.Contains("System.IAsyncDisposable"))
            {
                code.AppendLine("        global::System.Threading.Tasks.ValueTask global::System.IAsyncDisposable.DisposeAsync() => this.DisposeAsync();");
            }

            EmitMembers(code, contract, methods);
            for (var index = 0; index < methods.Length; index++)
            {
                EmitOperation(code, methods[index], name, index);
                EmitArguments(code, methods[index], index);
                EmitInvoker(code, methods[index], index);
            }

            code.AppendLine("    }");

            code.AppendLine($"    internal sealed class {name}Aspect<{Target}> : {name}Implementation<{Target}>, global::System.IDisposable, global::System.IAsyncDisposable where {Target} : class, {TypeName(contract)}").AppendLine("    {");
            code.AppendLine($"        internal {name}Aspect({Target} target, global::System.IServiceProvider services, global::SimpleProxy.Configuration.SimpleProxyConfiguration configuration, {Core}Interfaces.IProxyOwnership? ownership = null) : base(target, services, configuration, ownership) {{ }}");
            code.AppendLine("        void global::System.IDisposable.Dispose() => this.Dispose();");
            code.AppendLine("        global::System.Threading.Tasks.ValueTask global::System.IAsyncDisposable.DisposeAsync() => this.DisposeAsync();");
            code.AppendLine("    }");

            code.AppendLine($"    internal static class {name}AspectFactory").AppendLine("    {");
            code.AppendLine("        [global::System.Runtime.CompilerServices.ModuleInitializer]");
            code.AppendLine("        internal static void Register()").AppendLine("        {");
            code.AppendLine($"            global::SimpleProxy.Core.Generation.GeneratedProxyRegistry<{TypeName(contract)}>.Register(static (target, services, configuration, ownership, disposable) => disposable ? new {name}Aspect<{TypeName(contract)}>(target, services, configuration, ownership) : new {name}Implementation<{TypeName(contract)}>(target, services, configuration, ownership), {name}AspectSites.FindImplementation);");
            code.AppendLine("        }").AppendLine("    }");

            if (namespaceName != null)
            {
                code.AppendLine("}");
            }

            return code.ToString();
        }

        /// <summary>
        /// Enumerates instance methods and accessors once per inherited interface
        /// </summary>
        /// <param name="contract">Root interface</param>
        /// <returns>Indexed operations</returns>
        private static IMethodSymbol[] Operations(INamedTypeSymbol contract) => contract.AllInterfaces.Concat(new[] { contract }).SelectMany(type => type.GetMembers()).OfType<IMethodSymbol>().Where(method => !method.IsStatic && method.DeclaredAccessibility == Accessibility.Public && !IsLifetimeMethod(method)).ToArray();

        /// <summary>
        /// Reserves framework disposal members for explicit proxy ownership
        /// </summary>
        /// <param name="method">Declared interface operation</param>
        /// <returns>Whether the member belongs to a framework disposal interface</returns>
        private static bool IsLifetimeMethod(IMethodSymbol method) => method.ContainingType.ToDisplayString() == "System.IDisposable" || method.ContainingType.ToDisplayString() == "System.IAsyncDisposable";

        /// <summary>
        /// Identifies types that cannot be stored in an ordinary generic struct
        /// </summary>
        /// <param name="type">Boundary type</param>
        /// <returns>Whether storage is unsupported</returns>
        private static bool UnsupportedType(ITypeSymbol type) => type.IsRefLikeType || type.TypeKind == TypeKind.Pointer || type.TypeKind == TypeKind.FunctionPointer;

        /// <summary>
        /// Identifies completion-aware task return shapes
        /// </summary>
        /// <param name="method">Operation to inspect</param>
        /// <returns>Whether completion is asynchronous</returns>
        private static bool IsAsync(IMethodSymbol method) => method.ReturnType is INamedTypeSymbol named && named.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks" && (named.Name == "Task" || named.Name == "ValueTask");

        /// <summary>
        /// Includes declaring-type arguments required by nested runtime generic definitions
        /// </summary>
        /// <param name="type">Constructed parameter type</param>
        /// <returns>Outer arguments followed by the nested type's own arguments</returns>
        private static IEnumerable<ITypeSymbol> AllTypeArguments(INamedTypeSymbol type)
        {
            if (type.ContainingType != null)
            {
                foreach (var argument in AllTypeArguments(type.ContainingType))
                {
                    yield return argument;
                }
            }

            foreach (var argument in type.TypeArguments)
            {
                yield return argument;
            }
        }

        /// <summary>
        /// Emits explicit members so inherited signature conflicts retain distinct contracts
        /// </summary>
        /// <param name="code">Source receiving members</param>
        /// <param name="contract">Root interface</param>
        /// <param name="methods">Indexed operations</param>
        private static void EmitMembers(StringBuilder code, INamedTypeSymbol contract, IMethodSymbol[] methods)
        {
            foreach (var type in contract.AllInterfaces.Concat(new[] { contract }))
            {
                foreach (var member in type.GetMembers().Where(member => !member.IsStatic && member.DeclaredAccessibility == Accessibility.Public))
                {
                    if (member is IMethodSymbol method && method.MethodKind == MethodKind.Ordinary)
                    {
                        if (IsLifetimeMethod(method))
                        {
                            continue;
                        }

                        var inheritedConstraint = string.Join(" ", method.TypeParameters.Where(parameter => parameter.HasReferenceTypeConstraint || parameter.HasValueTypeConstraint || HasNullableParameter(method.ReturnType, parameter) || method.Parameters.Any(argument => HasNullableParameter(argument.Type, parameter))).Select(parameter => "where @" + parameter.Name + " : " + (parameter.IsValueType ? "struct" : parameter.IsReferenceType ? "class" : "default")));
                        code.AppendLine($"        {TypeName(method.ReturnType)} {TypeName(type)}.@{method.Name}{Generic(method)}({Parameters(method)}) {inheritedConstraint} => this.Operation{Array.IndexOf(methods, method)}{Generic(method)}({Arguments(method)});");
                    }
                    else if (member is IPropertySymbol property)
                    {
                        var suffix = property.IsIndexer ? "this[" + string.Join(", ", property.Parameters.Select(parameter => TypeName(parameter.Type) + " @" + parameter.Name)) + "]" : "@" + property.Name;
                        code.AppendLine($"        {TypeName(property.Type)} {TypeName(type)}.{suffix}").AppendLine("        {");

                        if (property.GetMethod is { DeclaredAccessibility: Accessibility.Public } getter)
                        {
                            code.AppendLine($"            get => this.Operation{Array.IndexOf(methods, getter)}({Arguments(getter)});");
                        }

                        if (property.SetMethod is { DeclaredAccessibility: Accessibility.Public } setter)
                        {
                            code.AppendLine($"            set => this.Operation{Array.IndexOf(methods, setter)}({Arguments(setter)});");
                        }

                        code.AppendLine("        }");
                    }
                    else if (member is IEventSymbol eventSymbol)
                    {
                        code.AppendLine($"        event {TypeName(eventSymbol.Type)} {TypeName(type)}.@{eventSymbol.Name}").AppendLine("        {");
                        code.AppendLine($"            add => this.Operation{Array.IndexOf(methods, eventSymbol.AddMethod!)}(@value);");
                        code.AppendLine($"            remove => this.Operation{Array.IndexOf(methods, eventSymbol.RemoveMethod!)}(@value);");
                        code.AppendLine("        }");
                    }
                }
            }
        }

        /// <summary>
        /// Emits direct dispatch or a typed lifecycle with reliable ref/out copy-back
        /// </summary>
        /// <param name="code">Source receiving the operation</param>
        /// <param name="method">Contract operation</param>
        /// <param name="name">Metadata owner</param>
        /// <param name="index">Operation identifier</param>
        private static void EmitOperation(StringBuilder code, IMethodSymbol method, string name, int index)
        {
            var declaredReturn = TypeName(method.ReturnType);
            var named = method.ReturnType as INamedTypeSymbol;
            var asynchronous = IsAsync(method);
            var hasAsyncResult = asynchronous && named!.TypeArguments.Length != 0;
            var result = asynchronous ? (hasAsyncResult ? TypeName(named!.TypeArguments[0]) : NoResult) : (method.ReturnsVoid ? NoResult : declaredReturn);
            var generic = Generic(method);
            code.AppendLine($"        private {declaredReturn} Operation{index}{generic}({Parameters(method)}) {Constraints(method)}").AppendLine("        {");
            code.AppendLine("            this.ThrowIfDisposed();").AppendLine($"            var __simpleProxyPlan = this.GetPlan({index});").AppendLine("            if (__simpleProxyPlan.IsEmpty)").AppendLine("            {");
            var direct = TargetCall(method, "this.Target", parameter => RefPrefix(parameter) + "@" + parameter.Name);
            code.AppendLine(method.ReturnsVoid ? $"                {direct};\n                return;" : $"                return {direct};");
            code.AppendLine("            }");
            var fields = string.Join(", ", method.Parameters.Select((parameter, position) => $"Arg{position} = " + (parameter.RefKind == RefKind.Out ? "default!" : "@" + parameter.Name)));
            code.AppendLine($"            var __simpleProxyArguments = new Arguments{index}{generic} {{ {fields} }};");
            var pipeline = asynchronous ? (named!.Name == "Task" ? "InvokeTask" : "InvokeValueTask") + (hasAsyncResult ? string.Empty : "Void") : "Invoke";
            var types = asynchronous && !hasAsyncResult ? $"{Target}, Arguments{index}{generic}, Invoker{index}{generic}" : $"{Target}, Arguments{index}{generic}, {result}, Invoker{index}{generic}";
            var pass = asynchronous ? "__simpleProxyArguments" : "ref __simpleProxyArguments";
            var closed = method.TypeParameters.Length == 0 ? string.Empty : $", {name}AspectSites.Closed{index}{generic}.Method";
            var invoke = $"{Core}AopPipeline.{pipeline}<{types}>(this.Target, {pass}, __simpleProxyPlan, this{closed})";
            var copyBack = method.Parameters.Where(parameter => parameter.RefKind == RefKind.Ref || parameter.RefKind == RefKind.Out).ToArray();

            if (copyBack.Length != 0)
            {
                code.AppendLine("            try").AppendLine("            {");
            }

            code.AppendLine(method.ReturnsVoid ? $"            {invoke};" : $"            return {invoke};");

            if (copyBack.Length != 0)
            {
                code.AppendLine("            }").AppendLine("            finally").AppendLine("            {");
                foreach (var parameter in copyBack)
                {
                    code.AppendLine($"                @{parameter.Name} = __simpleProxyArguments.Arg{parameter.Ordinal};");
                }

                code.AppendLine("            }");
            }

            code.AppendLine("        }");
        }

        /// <summary>
        /// Emits typed mutable argument storage without an object array
        /// </summary>
        /// <param name="code">Source receiving storage</param>
        /// <param name="method">Operation declaring arguments</param>
        /// <param name="index">Storage identifier</param>
        private static void EmitArguments(StringBuilder code, IMethodSymbol method, int index)
        {
            code.AppendLine($"        private struct Arguments{index}{Generic(method)} : {Core}Interfaces.IInvocationArguments {Constraints(method)}").AppendLine("        {");
            for (var position = 0; position < method.Parameters.Length; position++)
            {
                code.AppendLine($"            public {TypeName(method.Parameters[position].Type)} Arg{position};");
            }

            code.AppendLine($"            public int Count => {method.Parameters.Length};");
            code.AppendLine("            public bool IsNull(int index)").AppendLine("            {").AppendLine("                switch (index)").AppendLine("                {");
            for (var position = 0; position < method.Parameters.Length; position++)
            {
                var type = method.Parameters[position].Type;
                var check = type.IsValueType && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T ? "false" : $"this.Arg{position} is null";
                code.AppendLine($"                    case {position}: return {check};");
            }

            code.AppendLine("                    default: throw new global::System.ArgumentOutOfRangeException(nameof(index));").AppendLine("                }").AppendLine("            }");
            code.AppendLine("            public __SimpleProxyValue Get<__SimpleProxyValue>(int index)").AppendLine("            {").AppendLine("                switch (index)").AppendLine("                {");
            for (var position = 0; position < method.Parameters.Length; position++)
            {
                code.AppendLine($"                    case {position}: return {Core}ArgumentValue.Cast<{TypeName(method.Parameters[position].Type)}, __SimpleProxyValue>(this.Arg{position});");
            }

            code.AppendLine("                    default: throw new global::System.ArgumentOutOfRangeException(nameof(index));").AppendLine("                }").AppendLine("            }");
            code.AppendLine("            public void Set<__SimpleProxyValue>(int index, __SimpleProxyValue value)").AppendLine("            {").AppendLine("                switch (index)").AppendLine("                {");
            for (var position = 0; position < method.Parameters.Length; position++)
            {
                code.AppendLine($"                    case {position}: this.Arg{position} = {Core}ArgumentValue.Cast<__SimpleProxyValue, {TypeName(method.Parameters[position].Type)}>(value); return;");
            }

            code.AppendLine("                    default: throw new global::System.ArgumentOutOfRangeException(nameof(index));").AppendLine("                }").AppendLine("            }");
            code.AppendLine("            public global::System.Type GetArgumentType(int index)").AppendLine("            {").AppendLine("                switch (index)").AppendLine("                {");
            for (var position = 0; position < method.Parameters.Length; position++)
            {
                code.AppendLine($"                    case {position}: return typeof({RuntimeType(method.Parameters[position].Type)});");
            }

            code.AppendLine("                    default: throw new global::System.ArgumentOutOfRangeException(nameof(index));").AppendLine("                }").AppendLine("            }").AppendLine("        }");
        }

        /// <summary>
        /// Emits static direct target calls for ordinary methods and accessors
        /// </summary>
        /// <param name="code">Source receiving the invoker</param>
        /// <param name="method">Target operation</param>
        /// <param name="index">Invoker identifier</param>
        private static void EmitInvoker(StringBuilder code, IMethodSymbol method, int index)
        {
            var result = method.ReturnsVoid ? NoResult : TypeName(method.ReturnType);
            var generic = Generic(method);
            code.AppendLine($"        private readonly struct Invoker{index}{generic} : {Core}Interfaces.ITargetInvoker<{Target}, Arguments{index}{generic}, {result}> {Constraints(method)}").AppendLine("        {");
            code.AppendLine($"            public static {result} Invoke({Target} target, ref Arguments{index}{generic} arguments)").AppendLine("            {");
            var call = TargetCall(method, "target", parameter => RefPrefix(parameter) + $"arguments.Arg{parameter.Ordinal}");
            code.AppendLine(method.ReturnsVoid ? $"                {call};\n                return default;" : $"                return {call};");
            code.AppendLine("            }").AppendLine("        }");
        }

        /// <summary>
        /// Builds a language-level method, property or event operation
        /// </summary>
        /// <param name="method">Declared operation</param>
        /// <param name="target">Target expression</param>
        /// <param name="argument">Argument expression formatter</param>
        /// <returns>Direct operation expression</returns>
        private static string TargetCall(IMethodSymbol method, string target, Func<IParameterSymbol, string> argument)
        {
            var receiver = $"(({TypeName(method.ContainingType)}){target})";

            if (method.AssociatedSymbol is IPropertySymbol property)
            {
                var access = property.IsIndexer ? "[" + string.Join(", ", method.Parameters.Take(property.Parameters.Length).Select(argument)) + "]" : ".@" + property.Name;
                return receiver + access + (method.MethodKind == MethodKind.PropertySet ? " = " + argument(method.Parameters.Last()) : string.Empty);
            }

            if (method.AssociatedSymbol is IEventSymbol eventSymbol)
            {
                return receiver + ".@" + eventSymbol.Name + (method.MethodKind == MethodKind.EventAdd ? " += " : " -= ") + argument(method.Parameters[0]);
            }

            return receiver + ".@" + method.Name + Generic(method) + "(" + string.Join(", ", method.Parameters.Select(argument)) + ")";
        }

        /// <summary>
        /// Formats generic method parameter lists
        /// </summary>
        /// <param name="method">Generic operation</param>
        /// <returns>Type argument list or an empty string</returns>
        private static string Generic(IMethodSymbol method) => method.TypeParameters.Length == 0 ? string.Empty : "<" + string.Join(", ", method.TypeParameters.Select(parameter => "@" + parameter.Name)) + ">";

        /// <summary>
        /// Detects nullable unconstrained method parameters requiring an explicit default constraint
        /// </summary>
        /// <param name="type">Type appearing in a method signature</param>
        /// <param name="parameter">Generic parameter to locate</param>
        /// <returns>Whether the signature contains this nullable generic parameter</returns>
        private static bool HasNullableParameter(ITypeSymbol type, ITypeParameterSymbol parameter)
        {
            return (SymbolEqualityComparer.Default.Equals(type, parameter) && type.NullableAnnotation == NullableAnnotation.Annotated)
                || (type is IArrayTypeSymbol array && HasNullableParameter(array.ElementType, parameter))
                || (type is INamedTypeSymbol named && named.TypeArguments.Any(argument => HasNullableParameter(argument, parameter)));
        }

        /// <summary>
        /// Reproduces constraints for generated private helpers and storage
        /// </summary>
        /// <param name="method">Operation declaring constraints</param>
        /// <returns>Constraint clauses</returns>
        private static string Constraints(IMethodSymbol method)
        {
            var clauses = new List<string>();
            foreach (var parameter in method.TypeParameters)
            {
                var constraints = new List<string>();

                if (parameter.HasUnmanagedTypeConstraint)
                {
                    constraints.Add("unmanaged");
                }
                else if (parameter.HasValueTypeConstraint)
                {
                    constraints.Add("struct");
                }
                else if (parameter.HasReferenceTypeConstraint)
                {
                    constraints.Add(parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
                }
                else if (parameter.HasNotNullConstraint)
                {
                    constraints.Add("notnull");
                }

                constraints.AddRange(parameter.ConstraintTypes.Select(TypeName));

                if (parameter.HasConstructorConstraint)
                {
                    constraints.Add("new()");
                }

                if (constraints.Count != 0)
                {
                    clauses.Add("where @" + parameter.Name + " : " + string.Join(", ", constraints));
                }
            }

            return string.Join(" ", clauses);
        }

        /// <summary>
        /// Formats parameter reference modifiers
        /// </summary>
        /// <param name="parameter">Operation parameter</param>
        /// <returns>Reference modifier or an empty string</returns>
        private static string RefPrefix(IParameterSymbol parameter) => parameter.RefKind == RefKind.Ref ? "ref " : parameter.RefKind == RefKind.Out ? "out " : parameter.RefKind == RefKind.In || parameter.RefKind == RefKind.RefReadOnlyParameter ? "in " : string.Empty;

        /// <summary>
        /// Formats declarations without repeating caller-side defaults
        /// </summary>
        /// <param name="method">Operation declaring parameters</param>
        /// <returns>Comma-separated declarations</returns>
        private static string Parameters(IMethodSymbol method) => string.Join(", ", method.Parameters.Select(parameter => RefPrefix(parameter) + TypeName(parameter.Type) + " @" + parameter.Name));

        /// <summary>
        /// Formats parameter references for generated helper calls
        /// </summary>
        /// <param name="method">Operation declaring parameters</param>
        /// <returns>Comma-separated argument expressions</returns>
        private static string Arguments(IMethodSymbol method) => string.Join(", ", method.Parameters.Select(parameter => RefPrefix(parameter) + "@" + parameter.Name));

        /// <summary>
        /// Formats C# types including nullable annotations
        /// </summary>
        /// <param name="type">Referenced type</param>
        /// <returns>Qualified C# type name</returns>
        private static string TypeName(ITypeSymbol type) => FormatType(type, Format);

        /// <summary>
        /// Uses CLR object storage for dynamic annotations so generated dispatch remains statically bound
        /// </summary>
        /// <param name="type">Type to render</param>
        /// <param name="format">Requested source or metadata display format</param>
        /// <returns>Qualified type syntax with dynamic represented as object</returns>
        private static string FormatType(ITypeSymbol type, SymbolDisplayFormat format) => string.Concat(type.ToDisplayParts(format).Select(part => part.Kind == SymbolDisplayPartKind.Keyword && part.ToString() == "dynamic" ? "object" : part.ToString()));

        /// <summary>
        /// Formats runtime types without nullable reference annotations
        /// </summary>
        /// <param name="type">Reflected type</param>
        /// <returns>Type name valid inside typeof</returns>
        private static string RuntimeType(ITypeSymbol type) => FormatType(type, RuntimeFormat);
    }
}
