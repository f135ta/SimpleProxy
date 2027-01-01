namespace SimpleProxy.CodeFixes
{
    using System.Collections.Immutable;
    using System.Composition;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CodeActions;
    using Microsoft.CodeAnalysis.CodeFixes;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    /// <summary>
    /// Offers safe option defaults or removal of an incompatible built-in annotation in the IDE
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BuiltinAspectCodeFixProvider))]
    [Shared]
    public sealed class BuiltinAspectCodeFixProvider : CodeFixProvider
    {
        /// <inheritdoc/>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create("SP1001", "SP1002", "SP1003", "SP1004");

        /// <inheritdoc/>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <inheritdoc/>
        public override Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            foreach (var diagnostic in context.Diagnostics)
            {
                if (diagnostic.Properties.TryGetValue("Replacement", out var replacement) && replacement != null)
                {
                    context.RegisterCodeFix(CodeAction.Create("Use " + replacement, token => ReplaceOptionAsync(context.Document, diagnostic, replacement, token), "SimpleProxy.Option." + replacement), diagnostic);
                }
                else if (diagnostic.Properties.ContainsKey("RemoveAttribute"))
                {
                    context.RegisterCodeFix(CodeAction.Create("Remove incompatible aspect annotation", token => RemoveAttributeAsync(context.Document, diagnostic, token), "SimpleProxy.RemoveAttribute"), diagnostic);
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Replaces only the diagnosed expression and preserves its surrounding comments
        /// </summary>
        /// <param name="document">Consumer source document</param>
        /// <param name="diagnostic">Option diagnostic</param>
        /// <param name="replacement">Safe replacement expression</param>
        /// <param name="cancellationToken">IDE operation cancellation</param>
        /// <returns>Corrected document</returns>
        private static async Task<Document> ReplaceOptionAsync(Document document, Diagnostic diagnostic, string replacement, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var expression = root?.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

            return root == null || expression == null ? document : document.WithSyntaxRoot(root.ReplaceNode(expression, SyntaxFactory.ParseExpression(replacement).WithTriviaFrom(expression)));
        }

        /// <summary>
        /// Removes the invalid annotation while retaining neighboring attributes and exterior trivia
        /// </summary>
        /// <param name="document">Consumer source document</param>
        /// <param name="diagnostic">Incompatible annotation diagnostic</param>
        /// <param name="cancellationToken">IDE operation cancellation</param>
        /// <returns>Corrected document</returns>
        private static async Task<Document> RemoveAttributeAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var attribute = root?.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<AttributeSyntax>().FirstOrDefault();

            if (root == null || attribute == null)
            {
                return document;
            }

            var target = attribute.Parent is AttributeListSyntax list && list.Attributes.Count == 1 ? (SyntaxNode)list : attribute;
            return document.WithSyntaxRoot(root.RemoveNode(target, SyntaxRemoveOptions.KeepExteriorTrivia)!);
        }
    }
}
