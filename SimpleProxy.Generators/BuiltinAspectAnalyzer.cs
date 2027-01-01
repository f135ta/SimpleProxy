namespace SimpleProxy.Generators
{
    using System.Collections.Immutable;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using Microsoft.CodeAnalysis.Diagnostics;

    /// <summary>
    /// Reports statically invalid built-in aspect declarations before proxy construction
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    internal sealed class BuiltinAspectAnalyzer : DiagnosticAnalyzer
    {
#pragma warning disable RS2008 // Diagnostic contracts are documented in the release notes
        private static readonly DiagnosticDescriptor Configuration = Rule("SP1001", "Invalid aspect option");
        private static readonly DiagnosticDescriptor CacheSignature = Rule("SP1002", "Unsupported cache operation");
        private static readonly DiagnosticDescriptor Contract = Rule("SP1003", "Invalid input contract");
        private static readonly DiagnosticDescriptor UnitOfWork = Rule("SP1004", "Invalid unit-of-work declaration");
#pragma warning restore RS2008

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Configuration, CacheSignature, Contract, UnitOfWork);

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
        }

        /// <summary>
        /// Creates a warning that remains configurable through normal compiler severity settings
        /// </summary>
        /// <param name="id">Stable diagnostic identifier</param>
        /// <param name="title">IDE diagnostic title</param>
        /// <returns>Built-in configuration rule</returns>
        private static DiagnosticDescriptor Rule(string id, string title) => new DiagnosticDescriptor(
            id,
            title,
            "{0}",
            "SimpleProxy.Configuration",
            DiagnosticSeverity.Warning,
            true);

        /// <summary>
        /// Checks declarations using resolved symbols so aliases and similarly named attributes remain distinct
        /// </summary>
        /// <param name="context">Method declaration analysis</param>
        private static void AnalyzeMethod(SymbolAnalysisContext context)
        {
            var method = (IMethodSymbol)context.Symbol;
            foreach (var attribute in method.GetAttributes())
            {
                switch (attribute.AttributeClass?.ToDisplayString())
                {
                    case "SimpleProxy.Caching.CacheAttribute":
                        AnalyzeCache(context, method, attribute);
                        break;
                    case "SimpleProxy.Logging.LogAttribute":
                        if (attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is int level && (level < 0 || level > 6))
                        {
                            ReportOption(context, attribute, null, "global::Microsoft.Extensions.Logging.LogLevel.Information", "Log level must be a defined LogLevel value");
                        }

                        break;
                    case "SimpleProxy.UnitOfWork.UnitOfWorkAttribute":
                        if (attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is INamedTypeSymbol type && !AcceptsContext(method, type))
                        {
                            ReportAttribute(context, UnitOfWork, attribute, "UnitOfWork requires a closed DbContext type and a parameter of that exact type");
                        }

                        break;
                }
            }

            foreach (var parameter in method.Parameters)
            {
                foreach (var attribute in parameter.GetAttributes())
                {
                    var name = attribute.AttributeClass?.ToDisplayString();

                    if (name != "SimpleProxy.Core.Contracts.NotEmptyAttribute" && name != "SimpleProxy.Core.Contracts.NotNullAttribute")
                    {
                        continue;
                    }

                    if (parameter.RefKind == RefKind.Out || (name == "SimpleProxy.Core.Contracts.NotEmptyAttribute" && parameter.Type.SpecialType != SpecialType.System_String))
                    {
                        ReportAttribute(context, Contract, attribute, "Input contracts cannot annotate out parameters; NotEmpty requires a string parameter");
                    }
                }
            }
        }

        /// <summary>
        /// Mirrors built-in scalar cache and lifetime constraints for statically known declarations
        /// </summary>
        /// <param name="context">Method analysis</param>
        /// <param name="method">Cache operation</param>
        /// <param name="attribute">Cache configuration</param>
        private static void AnalyzeCache(SymbolAnalysisContext context, IMethodSymbol method, AttributeData attribute)
        {
            foreach (var option in attribute.NamedArguments)
            {
                if (option.Key == "MillisecondsToExpire" && option.Value.Value is int lifetime && lifetime < 0)
                {
                    ReportOption(context, attribute, option.Key, "0", "Cache lifetime must be nonnegative");
                }
                else if (option.Key == "MaximumEntries" && option.Value.Value is int capacity && capacity <= 0)
                {
                    ReportOption(context, attribute, option.Key, "256", "MaximumEntries must be positive");
                }
                else if (option.Key == "CoalesceMisses" && option.Value.Value is true && !IsAsyncResult(method.ReturnType))
                {
                    ReportOption(context, attribute, option.Key, "false", "Concurrent cache miss sharing requires Task<T> or ValueTask<T>");
                }
            }

            if (method.ReturnsVoid || IsResultlessTask(method.ReturnType) || method.Parameters.Any(parameter => parameter.RefKind != RefKind.None || !IsCacheScalar(parameter.Type)))
            {
                ReportAttribute(context, CacheSignature, attribute, "Cache requires a result-bearing operation with immutable scalar by-value arguments");
            }
        }

        /// <summary>
        /// Identifies the supported generic asynchronous result shapes
        /// </summary>
        /// <param name="type">Declared return type</param>
        /// <returns>Whether the result can participate in awaited miss sharing</returns>
        private static bool IsAsyncResult(ITypeSymbol type) => type is INamedTypeSymbol named && named.Arity == 1 && named.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks" && (named.Name == "Task" || named.Name == "ValueTask");

        /// <summary>
        /// Rejects tasks with no logical result to cache
        /// </summary>
        /// <param name="type">Declared return type</param>
        /// <returns>Whether the task has no result</returns>
        private static bool IsResultlessTask(ITypeSymbol type) => type is INamedTypeSymbol named && named.Arity == 0 && named.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks" && (named.Name == "Task" || named.Name == "ValueTask");

        /// <summary>
        /// Accepts the same immutable scalar set as runtime key construction, deferring open generic types
        /// </summary>
        /// <param name="type">Declared argument type</param>
        /// <returns>Whether the argument can be statically accepted</returns>
        private static bool IsCacheScalar(ITypeSymbol type)
        {
            if (type is INamedTypeSymbol nullable && nullable.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                return IsCacheScalar(nullable.TypeArguments[0]);
            }

            if (type.TypeKind == TypeKind.TypeParameter || type.TypeKind == TypeKind.Enum)
            {
                return true;
            }

            switch (type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", string.Empty).TrimEnd('?'))
            {
                case "string": case "bool": case "char": case "byte": case "sbyte": case "short": case "ushort":
                case "int": case "uint": case "long": case "ulong": case "float": case "double": case "decimal":
                case "System.String": case "System.Boolean": case "System.Char": case "System.Byte": case "System.SByte":
                case "System.Int16": case "System.UInt16": case "System.Int32": case "System.UInt32": case "System.Int64": case "System.UInt64":
                case "System.Single": case "System.Double": case "System.Decimal": case "System.Guid": case "System.DateTime":
                case "System.DateTimeOffset": case "System.DateOnly": case "System.TimeOnly": case "System.TimeSpan": case "System.Threading.CancellationToken":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Finds the exact closed context parameter without capturing a mutable analysis symbol
        /// </summary>
        /// <param name="method">Operation being checked</param>
        /// <param name="contextType">Declared context type</param>
        /// <returns>Whether the declaration can receive the configured context</returns>
        private static bool AcceptsContext(IMethodSymbol method, INamedTypeSymbol contextType)
        {
            if (contextType.IsUnboundGenericType || !IsContext(contextType))
            {
                return false;
            }

            foreach (var parameter in method.Parameters)
            {
                if (SymbolEqualityComparer.Default.Equals(parameter.Type, contextType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks context inheritance without loading the optional EF assembly into the analyzer
        /// </summary>
        /// <param name="type">Declared context type</param>
        /// <returns>Whether the declaration derives from DbContext</returns>
        private static bool IsContext(INamedTypeSymbol type)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.ToDisplayString() == "Microsoft.EntityFrameworkCore.DbContext")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Points a correction at the exact option expression rather than replacing the whole annotation
        /// </summary>
        /// <param name="context">Method analysis</param>
        /// <param name="attribute">Owning annotation</param>
        /// <param name="option">Named property or null for the first constructor argument</param>
        /// <param name="replacement">Safe default expression offered by the IDE</param>
        /// <param name="message">Actionable explanation</param>
        private static void ReportOption(SymbolAnalysisContext context, AttributeData attribute, string? option, string replacement, string message)
        {
            var syntax = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken) as AttributeSyntax;
            var argument = option == null ? syntax?.ArgumentList?.Arguments.FirstOrDefault() : syntax?.ArgumentList?.Arguments.FirstOrDefault(item => item.NameEquals?.Name.Identifier.ValueText == option);

            if (argument != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(Configuration, argument.Expression.GetLocation(), ImmutableDictionary<string, string?>.Empty.Add("Replacement", replacement), message));
            }
        }

        /// <summary>
        /// Offers removal of an incompatible annotation while leaving its method and other attributes intact
        /// </summary>
        /// <param name="context">Method analysis</param>
        /// <param name="rule">Configuration rule</param>
        /// <param name="attribute">Invalid annotation</param>
        /// <param name="message">Actionable explanation</param>
        private static void ReportAttribute(SymbolAnalysisContext context, DiagnosticDescriptor rule, AttributeData attribute, string message)
        {
            var syntax = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken);

            if (syntax != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(rule, syntax.GetLocation(), ImmutableDictionary<string, string?>.Empty.Add("RemoveAttribute", "true"), message));
            }
        }
    }
}
