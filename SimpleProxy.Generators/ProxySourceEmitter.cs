namespace SimpleProxy.Generators
{
    using System.Globalization;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;

    /// <summary>
    /// Creates deterministic source models for explicit and automatically discovered interface roots
    /// </summary>
    internal static class ProxySourceEmitter
    {
        /// <summary>
        /// Validates an explicitly named interface generation root
        /// </summary>
        /// <param name="contract">Selected interface</param>
        /// <param name="attribute">Requested naming annotation</param>
        /// <returns>Typed proxy source or a contract diagnostic</returns>
        internal static ProxySource Create(INamedTypeSymbol contract, AttributeData attribute)
        {
            var name = attribute.ConstructorArguments[0].Value as string ?? string.Empty;
            var hint = GetAutomaticName(contract) + ".Proxy.g.cs";

            if (!SyntaxFacts.IsValidIdentifier(name) || ContainsOpenType(contract))
            {
                return new ProxySource(hint, string.Empty, "GenerateProxy annotations require a valid proxy name and a non-generic interface; use a closed Proxy.Create or service registration call for generic contracts");
            }

            return CreateValidated(contract, name, hint, contract.ContainingAssembly);
        }

        /// <summary>
        /// Creates a proxy discovered from a concrete consumer factory or registration call
        /// </summary>
        /// <param name="contract">Closed interface selected by consumer code</param>
        /// <param name="consumerAssembly">Assembly receiving generated declarations</param>
        /// <returns>Deterministic generated output or a contract diagnostic</returns>
        internal static ProxySource CreateForUse(INamedTypeSymbol contract, IAssemblySymbol consumerAssembly)
        {
            var name = GetAutomaticName(contract);
            return CreateValidated(contract, name, name + ".Proxy.g.cs", consumerAssembly);
        }

        /// <summary>
        /// Creates a stable short hint without collapsing namespace separators or nested names
        /// </summary>
        /// <param name="contract">Selected closed interface</param>
        /// <returns>Stable generated identifier</returns>
        private static string GetAutomaticName(INamedTypeSymbol contract)
        {
            var identity = contract.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var hash = 14695981039346656037UL;
            foreach (var character in identity)
            {
                hash = unchecked((hash ^ character) * 1099511628211UL);
            }

            var name = "InterfaceProxy_" + hash.ToString("x16", CultureInfo.InvariantCulture);
            return name;
        }

        /// <summary>
        /// Identifies unresolved parameters in a contract, its containing types or array arguments
        /// </summary>
        /// <param name="type">Selected contract or nested argument</param>
        /// <returns>Whether generation needs a concrete consumer root</returns>
        internal static bool ContainsOpenType(ITypeSymbol type) => type.TypeKind == TypeKind.TypeParameter || (type is IArrayTypeSymbol array && ContainsOpenType(array.ElementType)) || (type is INamedTypeSymbol named && (named.IsUnboundGenericType || named.TypeArguments.Any(ContainsOpenType) || (named.ContainingType != null && ContainsOpenType(named.ContainingType))));

        /// <summary>
        /// Applies shared shape validation before emitting a complete implementation
        /// </summary>
        /// <param name="contract">Selected interface</param>
        /// <param name="name">Generated type prefix</param>
        /// <param name="hint">Unique output file name</param>
        /// <param name="consumerAssembly">Assembly whose declarations may collide with generated types</param>
        /// <returns>Complete generated source or a diagnostic</returns>
        private static ProxySource CreateValidated(INamedTypeSymbol contract, string name, string hint, IAssemblySymbol consumerAssembly)
        {
            var unsupported = AspectProxyEmitter.Validate(contract);

            if (unsupported != null)
            {
                return new ProxySource(hint, string.Empty, contract.ToDisplayString() + ": " + unsupported);
            }

            var scope = contract.ContainingNamespace;
            var typeKey = (scope.IsGlobalNamespace ? string.Empty : scope.ToDisplayString() + ".") + name;

            if (consumerAssembly.GetTypeByMetadataName(typeKey + "Implementation`1") != null || consumerAssembly.GetTypeByMetadataName(typeKey + "Aspect`1") != null || consumerAssembly.GetTypeByMetadataName(typeKey + "AspectSites") != null || consumerAssembly.GetTypeByMetadataName(typeKey + "AspectFactory") != null)
            {
                return new ProxySource(hint, string.Empty, contract.ToDisplayString() + ": generated proxy name already exists; choose a different GenerateProxy name");
            }

            return new ProxySource(hint, AspectProxyEmitter.Create(contract, name, consumerAssembly), typeKey: typeKey);
        }
    }
}
