namespace SimpleProxy.Tests.Generation
{
    using System;
    using System.IO;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using NUnit.Framework;

    /// <summary>
    /// Guards compiler-selected metadata roots used by native and trimmed consumers
    /// </summary>
    public sealed partial class GeneratorCompilationTests
    {
        /// <summary>
        /// Preserves inaccessible nested implementation metadata with linker-compatible declaration identities
        /// </summary>
        [Test]
        public void Given_PrivateNestedTarget_When_Generated_Should_RootExplicitImplementationMetadata()
        {
            const string source = "namespace Consumer { [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { int Read(int value); } public class Container { private sealed class Target : IContract { int IContract.Read(int value) => value; } } }";
            var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(CreateCompilation(source), out var output, out var diagnostics);
            Assert.That(diagnostics.Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
            var generated = driver.GetRunResult().GeneratedTrees.Single().ToString();
            Assert.That(generated, Does.Contain("\"Consumer.Container.Target\", \"GeneratorConsumer\""));
            Assert.That(generated, Does.Contain("definition.FullName == \"Consumer.Container+Target\""));
            Assert.That(generated, Does.Contain("\"Consumer.IContract.Read\""));
            Assert.That(generated, Does.Not.Contain("GetInterfaceMap("));
        }

        /// <summary>
        /// Matches generic parameters structurally instead of constructing open generic runtime types
        /// </summary>
        [Test]
        public void Given_NestedGenericSignature_When_Generated_Should_AvoidDynamicTypeConstruction()
        {
            const string source = "namespace Consumer { public class Outer<T> { public class Inner<U> { } } [SimpleProxy.Core.Generation.GenerateProxy(\"Generated\")] public interface IContract { Outer<int>.Inner<T> Echo<T>(Outer<int>.Inner<T> value); } }";
            var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(CreateCompilation(source), out var output, out var diagnostics);
            Assert.That(diagnostics.Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
            Assert.That(output.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
            var generated = driver.GetRunResult().GeneratedTrees.Single().ToString();
            Assert.That(generated, Does.Contain("Consumer.Outer`1+Inner`1<System.Int32,!!0>"));
            Assert.That(generated, Does.Not.Contain("MakeGenericType("));
        }

        /// <summary>
        /// Discovers implementation metadata supplied by referenced application libraries
        /// </summary>
        [Test]
        public void Given_ReferencedTarget_When_Generated_Should_IncludeItsMetadataMapping()
        {
            const string librarySource = "namespace Shared { [SimpleProxy.Core.Generation.GenerateProxy(\"LibraryContract\")] public interface IContract { int Read(); } public sealed class Target : IContract { public int Read() => 42; } }";
            var library = CreateCompilation(librarySource).WithAssemblyName("NativeMetadataLibrary");
            using (var image = new MemoryStream())
            {
                var emitted = library.Emit(image);
                Assert.That(emitted.Success, Is.True, string.Join(Environment.NewLine, emitted.Diagnostics));
                const string source = "using SimpleProxy.Extensions; public static class Setup { public static void Configure(Microsoft.Extensions.DependencyInjection.IServiceCollection services) { services.AddScopedWithProxy<Shared.IContract, Shared.Target>(); } }";
                var input = CreateCompilation(source).AddReferences(MetadataReference.CreateFromImage(image.ToArray()));
                var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);
                Assert.That(diagnostics.Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
                Assert.That(output.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error), Is.Empty);
                Assert.That(driver.GetRunResult().GeneratedTrees.Single().ToString(), Does.Contain("\"Shared.Target\", \"NativeMetadataLibrary\""));
            }
        }
    }
}
