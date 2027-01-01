#nullable enable
namespace SimpleProxy.Tests.Generation
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using CodeFixes;
    using Generators;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CodeActions;
    using Microsoft.CodeAnalysis.CodeFixes;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Diagnostics;
    using Microsoft.CodeAnalysis.Text;
    using NUnit.Framework;

    /// <summary>
    /// Executes compiler diagnostics and real IDE document fixes against consumer source
    /// </summary>
    public sealed class BuiltinDiagnosticTests
    {
        private static readonly ImmutableArray<MetadataReference> References = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? throw new InvalidOperationException("The host must expose platform assemblies")).Split(Path.PathSeparator).Select(path => MetadataReference.CreateFromFile(path)).Cast<MetadataReference>().ToImmutableArray();

        /// <summary>
        /// Corrects malformed built-in declarations and verifies the resulting consumer compiles cleanly
        /// </summary>
        /// <param name="declaration">Invalid consumer member</param>
        /// <param name="id">Expected diagnostic</param>
        /// <param name="expected">Expected corrected text</param>
        [TestCase("[SimpleProxy.Caching.Cache(MaximumEntries = 0)] int Read();", "SP1001", "MaximumEntries = 256")]
        [TestCase("[SimpleProxy.Caching.Cache(MillisecondsToExpire = -1)] int Read();", "SP1001", "MillisecondsToExpire = 0")]
        [TestCase("[SimpleProxy.Caching.Cache(CoalesceMisses = true)] int Read();", "SP1001", "CoalesceMisses = false")]
        [TestCase("[SimpleProxy.Logging.Log((Microsoft.Extensions.Logging.LogLevel)99)] int Read();", "SP1001", "global::Microsoft.Extensions.Logging.LogLevel.Information")]
        [TestCase("[SimpleProxy.Caching.Cache] void Read();", "SP1002", "void Read()")]
        [TestCase("[System.Obsolete, SimpleProxy.Caching.Cache] int Read(System.Collections.Generic.List<int> values);", "SP1002", "System.Obsolete")]
        [TestCase("void Read([SimpleProxy.Core.Contracts.NotEmpty] int value);", "SP1003", "int value")]
        [TestCase("void Read([SimpleProxy.Core.Contracts.NotNull] out string value);", "SP1003", "out string value")]
        [TestCase("[SimpleProxy.UnitOfWork.UnitOfWork(typeof(Microsoft.EntityFrameworkCore.DbContext))] void Read();", "SP1004", "void Read()")]
        public async Task Given_InvalidBuiltin_When_FixApplied_Should_CompileWithoutDiagnostic(string declaration, string id, string expected)
        {
            using (var workspace = new AdhocWorkspace())
            {
                var project = workspace.AddProject("Consumer", LanguageNames.CSharp).WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).WithParseOptions(new CSharpParseOptions(LanguageVersion.Preview)).WithMetadataReferences(References);
                var document = project.AddDocument("Consumer.cs", SourceText.From("#nullable enable\npublic interface IConsumer { " + declaration + " }"));
                var diagnostics = await AnalyzeAsync(document);
                var diagnostic = diagnostics.Single(item => item.Id == id);
                var fixes = new List<CodeAction>();
                var provider = new BuiltinAspectCodeFixProvider();
                await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (fix, _) => { fixes.Add(fix); }, CancellationToken.None));
                Assert.That(fixes, Has.Count.EqualTo(1));
                var operations = await fixes[0].GetOperationsAsync(CancellationToken.None);
                var changed = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution.GetDocument(document.Id)!;
                Assert.That((await changed.GetTextAsync()).ToString(), Does.Contain(expected));
                Assert.That(await AnalyzeAsync(changed), Is.Empty);
            }
        }

        /// <summary>
        /// Accepts valid scalar/generic contracts and ignores attributes unrelated to this library
        /// </summary>
        [Test]
        public async Task Given_ValidAndUnrelatedDeclarations_When_Analyzed_Should_ReportNothing()
        {
            using (var workspace = new AdhocWorkspace())
            {
                var project = workspace.AddProject("Consumer", LanguageNames.CSharp).WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).WithMetadataReferences(References);
                const string source = "using CacheAlias = SimpleProxy.Caching.CacheAttribute; public interface IConsumer { [CacheAlias] int Read(int? value, System.Guid id, System.DateOnly date); [CacheAlias(CoalesceMisses=true)] System.Threading.Tasks.ValueTask<string> ReadAsync(string key, System.Threading.CancellationToken token); [CacheAlias] T Echo<T>(T value); void Accept([SimpleProxy.Core.Contracts.NotNull] int value); }";
                Assert.That(await AnalyzeAsync(project.AddDocument("Consumer.cs", SourceText.From(source))), Is.Empty);
            }
        }

        /// <summary>
        /// Runs the real analyzer after checking the consumer has no unrelated compiler errors
        /// </summary>
        /// <param name="document">Consumer source document</param>
        /// <returns>Built-in aspect diagnostics</returns>
        private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(Document document)
        {
            var compilation = (await document.Project.GetCompilationAsync())!;
            Assert.That(compilation.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
            return await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new BuiltinAspectAnalyzer())).GetAnalyzerDiagnosticsAsync();
        }
    }
}
