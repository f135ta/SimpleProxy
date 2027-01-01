namespace SimpleProxy.Tests.Generation
{
    using System;
    using System.Collections.Immutable;
    using System.IO;
    using System.Linq;
    using Generators;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using NUnit.Framework;

    /// <summary>
    /// Compiles consumer inputs through the real generator and checks emitted code and diagnostics
    /// </summary>
    public sealed partial class GeneratorCompilationTests
    {
        private static readonly CSharpParseOptions ParseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        private static readonly ImmutableArray<MetadataReference> References = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? throw new InvalidOperationException("The test host must expose trusted platform assemblies")).Split(Path.PathSeparator).Append(typeof(Proxy).Assembly.Location).Distinct(StringComparer.OrdinalIgnoreCase).Select(path => MetadataReference.CreateFromFile(path)).Cast<MetadataReference>().ToImmutableArray();

        /// <summary>
        /// Verifies supported consumer signatures compile without generated errors
        /// </summary>
        /// <param name="members">Contract declarations</param>
        [TestCase("int Echo(int value); string? Text(string? value);")]
        [TestCase("T? Echo<T>(T? value); T? Ref<T>(T? value) where T : class;")]
        [TestCase("void Update(ref int value, out string text, in int offset);")]
        [TestCase("int this[int index] { get; set; } event System.Action? Changed;")]
        [TestCase("(T Value, int Count) Echo<T>((T Value, int Count) value);")]
        [TestCase("dynamic Echo(dynamic value);")]
        [TestCase("__TValue Echo<__TValue>(__TValue value);")]
        [TestCase("T? Create<T>(T? value) where T : System.IO.Stream;")]
        [TestCase("System.Collections.Generic.Dictionary<T, (string?, int?)[]> Echo<T>(System.Collections.Generic.Dictionary<T, (string?, int?)[]> value) where T : notnull;")]
        [TestCase("void Many(int a, int b, int c, int d, int e, int f, int g, params int[] rest);")]
        [TestCase("T Create<T>() where T : class, new();")]
        [TestCase("T? Echo<T>(T? value) where T : System.IO.Stream?;")]
        public void Given_SupportedContract_When_Generated_Should_CompileCompleteConsumer(string members)
        {
            var input = CreateCompilation("#nullable enable\nnamespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { " + members + " } }");
            Assert.That(input.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
            Assert.That(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(driver.GetRunResult().Results.Single().GeneratedSources.Length, Is.EqualTo(1));
        }

        /// <summary>
        /// Verifies unsupported but valid language signatures produce an actionable generator diagnostic
        /// </summary>
        /// <param name="members">Unsupported contract declaration</param>
        /// <param name="message">Expected diagnostic explanation</param>
        [TestCase("ref int Read();", "Ref returns")]
        [TestCase("System.Span<int> Read();", "ref-like")]
        [TestCase("void Read(System.Span<int> value);", "ref-like")]
        [TestCase("static abstract int Read();", "Static abstract")]
        [TestCase("int Value { get; init; }", "Init-only")]
        [TestCase("System.Threading.Tasks.Task<int> Read(ref int value);", "ref, out or in")]
        [TestCase("protected abstract int Read();", "Non-public abstract")]
        public void Given_UnsupportedContract_When_Generated_Should_ReportExplicitDiagnostic(string members, string message)
        {
            var input = CreateCompilation("namespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { " + members + " } }");
            Assert.That(input.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            var result = CreateDriver().RunGenerators(input).GetRunResult();
            var diagnostic = result.Diagnostics.Single(item => item.Id == "SPG001");
            Assert.That(diagnostic.GetMessage(), Does.Contain(message));
            Assert.That(result.Results.Single().GeneratedSources, Is.Empty);
        }

        /// <summary>
        /// Verifies identical inputs produce byte-identical generated output on incremental reruns
        /// </summary>
        [Test]
        public void Given_UnchangedConsumer_When_GeneratorReruns_Should_KeepDeterministicSource()
        {
            var input = CreateCompilation("namespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { int Echo(int value); } }");
            var first = CreateDriver().RunGenerators(input);
            var second = first.RunGenerators(input);
            Assert.That(second.GetRunResult().GeneratedTrees.Single().ToString(), Is.EqualTo(first.GetRunResult().GeneratedTrees.Single().ToString()));
        }

        /// <summary>
        /// Verifies concrete factory and registration calls produce one constructor per closed contract
        /// </summary>
        /// <param name="registration">Consumer registration statements</param>
        [TestCase("services.AddScopedWithProxy<IContract, Target>(); services.AddTransientWithProxy<IContract, Target>();")]
        [TestCase("services?.AddScopedWithProxy<IContract, Target>();")]
        public void Given_ClosedRegistration_When_Discovered_Should_GenerateOneCompilableFactory(string registration)
        {
            var source = "using SimpleProxy.Extensions; namespace Consumer { public interface IContract { int Read(); } public sealed class Target : IContract { public int Read() => 42; } public static class Setup { public static void Configure(Microsoft.Extensions.DependencyInjection.IServiceCollection services) { " + registration + " } } }";
            var input = CreateCompilation(source);
            Assert.That(input.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
            Assert.That(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(driver.GetRunResult().Results.Single().GeneratedSources.Length, Is.EqualTo(1));
        }

        /// <summary>
        /// Verifies nested generic and nullable tuple metadata expressions compile
        /// </summary>
        [Test]
        public void Given_NestedGenericParameter_When_Generated_Should_IncludeOuterTypeArguments()
        {
            var input = CreateCompilation("namespace Consumer { public class Outer<T> { public class Inner<U> { } } [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { Outer<int>.Inner<T> Echo<T>(Outer<int>.Inner<T> value); } }");
            CreateDriver().RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
            Assert.That(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
        }

        /// <summary>
        /// Verifies invalid naming and inaccessible concrete roots produce diagnostics without crashing generation
        /// </summary>
        /// <param name="source">Complete valid consumer input</param>
        /// <param name="message">Expected diagnostic explanation</param>
        [TestCase("namespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"not valid\")] public interface IContract { int Read(); } }", "valid proxy name")]
        [TestCase("namespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"Same\")] public interface IA { int Read(); } [SimpleProxy.Core.Generation.GenerateProxy(\"Same\")] public interface IB { int Read(); } }", "multiple contracts")]
        [TestCase("namespace Consumer { public class GeneratedAspect<T> { } [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { int Read(); } }", "already exists")]
        [TestCase("namespace Consumer { public class Outer<T> { [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { int Read(); } } }", "non-generic interface")]
        [TestCase("namespace Consumer { public class Target { } public static class Setup { public static void Use(System.IServiceProvider provider, SimpleProxy.Configuration.SimpleProxyConfiguration configuration) { SimpleProxy.Proxy.Create<Target>(new Target(), provider, configuration); } } }", "interfaces")]
        [TestCase("namespace Consumer { public interface IContract<T> { T Read(T value); } public class Outer { private class Hidden { } private class Target : IContract<Hidden> { public Hidden Read(Hidden value) => value; } public static void Use(System.IServiceProvider provider, SimpleProxy.Configuration.SimpleProxyConfiguration configuration) { SimpleProxy.Proxy.Create<IContract<Hidden>>(new Target(), provider, configuration); } } }", "accessible")]
        public void Given_InvalidConcreteRoot_When_Generated_Should_ReportActionableDiagnostic(string source, string message)
        {
            var input = CreateCompilation(source);
            Assert.That(input.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            var result = CreateDriver().RunGenerators(input).GetRunResult();
            Assert.That(result.Diagnostics.Where(diagnostic => diagnostic.Id == "SPG001").Select(diagnostic => diagnostic.GetMessage()), Has.Some.Contains(message));
            Assert.That(result.Results.Single().GeneratedSources, Is.Empty);
        }

        /// <summary>
        /// Verifies namespace separators cannot collapse two distinct roots into one output file
        /// </summary>
        [Test]
        public void Given_SimilarQualifiedNames_When_Generated_Should_KeepDistinctOutputHints()
        {
            const string source = "namespace A_B.C { [SimpleProxy.Core.Generation.GenerateProxy(\"Shared\")] public interface IContract { int Read(); } } namespace A.B_C { [SimpleProxy.Core.Generation.GenerateProxy(\"Shared\")] public interface IContract { int Read(); } }";
            var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(CreateCompilation(source), out var output, out var diagnostics);
            Assert.That(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(driver.GetRunResult().Results.Single().GeneratedSources.Length, Is.EqualTo(2));
        }

        /// <summary>
        /// Verifies referenced libraries and consumers can independently register one shared interface
        /// </summary>
        [Test]
        public void Given_ReferencedLibraryAlreadyGenerated_When_ConsumerRegistersContract_Should_CompileWithoutNameConflict()
        {
            const string librarySource = "using SimpleProxy.Extensions; namespace Shared { public interface IContract { int Read(); } public sealed class Target : IContract { public int Read() => 42; } public static class Setup { public static void Configure(Microsoft.Extensions.DependencyInjection.IServiceCollection services) { services.AddScopedWithProxy<IContract, Target>(); } } }";
            CreateDriver().RunGeneratorsAndUpdateCompilation(CreateCompilation(librarySource).WithAssemblyName("GeneratorLibrary"), out var library, out var libraryDiagnostics);
            Assert.That(libraryDiagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            using (var image = new MemoryStream())
            {
                var emitted = library.Emit(image);
                Assert.That(emitted.Success, Is.True, string.Join(Environment.NewLine, emitted.Diagnostics));
                const string source = "using SimpleProxy.Extensions; public static class ConsumerSetup { public static void Configure(Microsoft.Extensions.DependencyInjection.IServiceCollection services) { services.AddScopedWithProxy<Shared.IContract, Shared.Target>(); } }";
                var input = CreateCompilation(source).AddReferences(MetadataReference.CreateFromImage(image.ToArray()));
                CreateDriver().RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
                Assert.That(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
                Assert.That(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error), Is.Empty);
            }
        }

        /// <summary>
        /// Verifies unrelated consumer assemblies cannot access implementation-only runtime helpers
        /// </summary>
        /// <param name="expression">Attempted implementation access from the consumer</param>
        /// <param name="diagnosticId">Compiler diagnostic for the inaccessible symbol</param>
        [TestCase("scope.Services", "CS1061")]
        [TestCase("scope.GetPlan(0)", "CS0122")]
        [TestCase("new SimpleProxy.Core.Contracts.ParameterContractAspect()", "CS0122")]
        public void Given_UnrelatedConsumer_When_InternalMembersReferenced_Should_ReportInaccessibleApi(string expression, string diagnosticId)
        {
            var source = "public static class Consumer { public static object Read(SimpleProxy.Core.Aop.AspectScope scope) => " + expression + "; }";
            var compilation = CreateCompilation(source);
            Assert.That(compilation.GetDiagnostics().Any(diagnostic => diagnostic.Id == diagnosticId), Is.True);
        }

        /// <summary>
        /// Creates a consumer compilation referencing the same installed framework and runtime as the test host
        /// </summary>
        /// <param name="source">Consumer source text</param>
        /// <returns>Compilation before generated source is added</returns>
        private static CSharpCompilation CreateCompilation(string source) => CSharpCompilation.Create("GeneratorConsumer", new[] { CSharpSyntaxTree.ParseText(source, ParseOptions) }, References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

        /// <summary>
        /// Creates the actual incremental generator driver with matching parse options
        /// </summary>
        /// <returns>Fresh generator driver</returns>
        private static CSharpGeneratorDriver CreateDriver() => CSharpGeneratorDriver.Create(new[] { new ProxyIncrementalGenerator().AsSourceGenerator() }, parseOptions: ParseOptions);
    }
}
