namespace SimpleProxy.Generators
{
    using System.Text;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Generates typed aspect proxies for selected interfaces
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    internal sealed class ProxyIncrementalGenerator : IIncrementalGenerator
    {
#pragma warning disable RS2008 // Generator diagnostics are documented with the library release notes
        private static readonly DiagnosticDescriptor Unsupported = new DiagnosticDescriptor(
            "SPG001",
            "Unsupported proxy contract",
            "{0}",
            "SimpleProxy.Generation",
            DiagnosticSeverity.Error,
            true);
#pragma warning restore RS2008

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var sources = context.SyntaxProvider.ForAttributeWithMetadataName("SimpleProxy.Core.Generation.GenerateProxyAttribute", static (node, _) => node is InterfaceDeclarationSyntax, static (attribute, _) => ProxySourceEmitter.Create((INamedTypeSymbol)attribute.TargetSymbol, attribute.Attributes[0]));
            var uses = context.SyntaxProvider.CreateSyntaxProvider(static (node, _) => IsFactoryCall(node), static (syntax, _) => FindSource(syntax)).Where(static source => source != null).Select(static (source, _) => source!).Collect();
            var validated = sources.Collect().Combine(uses).SelectMany(static (pair, _) => ValidateRoots(pair.Left.AddRange(pair.Right)));
            context.RegisterSourceOutput(validated, static (production, source) =>
            {
                if (source.Error != null)
                {
                    production.ReportDiagnostic(Diagnostic.Create(Unsupported, Location.None, source.Error));
                }
                else
                {
                    production.AddSource(source.Hint, Microsoft.CodeAnalysis.Text.SourceText.From(source.Source, Encoding.UTF8));
                }
            });
        }

        /// <summary>
        /// Rejects ambiguous named roots while keeping repeated concrete uses deduplicated
        /// </summary>
        /// <param name="models">Explicit and discovered source models</param>
        /// <returns>Unique sources or actionable name-collision diagnostics</returns>
        private static IEnumerable<ProxySource> ValidateRoots(IEnumerable<ProxySource> models)
        {
            var all = models.ToArray();
            var collisions = new HashSet<string>(all.Where(model => model.Error == null).GroupBy(model => model.TypeKey).Where(group => group.Select(model => model.Hint).Distinct().Count() > 1).Select(group => group.Key), StringComparer.Ordinal);
            foreach (var model in all.GroupBy(model => model.Hint).Select(group => group.First()).OrderBy(model => model.Hint, StringComparer.Ordinal))
            {
                yield return model.Error == null && collisions.Contains(model.TypeKey)
                    ? new ProxySource(model.Hint, string.Empty, "Generated proxy name '" + model.TypeKey + "' selects multiple contracts; choose distinct GenerateProxy names", model.TypeKey)
                    : model;
            }
        }

        /// <summary>
        /// Discovers closed interfaces used by public proxy creation without requiring annotations
        /// </summary>
        /// <param name="syntax">Semantically bound consumer invocation</param>
        /// <returns>Generated source model or null when generation is not applicable</returns>
        private static ProxySource? FindSource(GeneratorSyntaxContext syntax)
        {
            var method = syntax.SemanticModel.GetSymbolInfo(syntax.Node).Symbol as IMethodSymbol;

            if (method == null || method.TypeArguments.Length == 0 || method.TypeArguments[0] is not INamedTypeSymbol contract || ContainsOpenType(contract))
            {
                return null;
            }

            var isDirect = method.Name == "Create" && method.ContainingType.ToDisplayString() == "SimpleProxy.Proxy";
            var isRegistration = (method.Name == "AddTransientWithProxy" || method.Name == "AddScopedWithProxy" || method.Name == "AddSingletonWithProxy") && method.ContainingType.ToDisplayString() == "SimpleProxy.Extensions.ServiceCollectionExtensions";

            if (!isDirect && !isRegistration)
            {
                return null;
            }

            if (SymbolEqualityComparer.Default.Equals(contract.ContainingAssembly, syntax.SemanticModel.Compilation.Assembly) && contract.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == "SimpleProxy.Core.Generation.GenerateProxyAttribute"))
            {
                return null;
            }

            return ProxySourceEmitter.CreateForUse(contract, syntax.SemanticModel.Compilation.Assembly);
        }

        /// <summary>
        /// Filters unrelated calls before requesting semantic binding
        /// </summary>
        /// <param name="node">Consumer syntax node</param>
        /// <returns>Whether the node could invoke the public proxy factory</returns>
        private static bool IsFactoryCall(SyntaxNode node)
        {
            if (node is not InvocationExpressionSyntax invocation)
            {
                return false;
            }

            var name = invocation.Expression is MemberAccessExpressionSyntax member ? member.Name : invocation.Expression is MemberBindingExpressionSyntax binding ? binding.Name : invocation.Expression as SimpleNameSyntax;
            var identifier = name?.Identifier.ValueText;
            return identifier == "Create" || identifier == "AddTransientWithProxy" || identifier == "AddScopedWithProxy" || identifier == "AddSingletonWithProxy";
        }

        /// <summary>
        /// Detects unresolved generic parameters that need a concrete consumer registration root
        /// </summary>
        /// <param name="type">Selected contract or nested type argument</param>
        /// <returns>Whether the type still contains open parameters</returns>
        private static bool ContainsOpenType(ITypeSymbol type) => ProxySourceEmitter.ContainsOpenType(type);
    }
}
