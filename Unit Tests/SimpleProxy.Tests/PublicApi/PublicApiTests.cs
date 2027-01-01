namespace SimpleProxy.Tests.PublicApi
{
    using System.Reflection;
    using Core.Aop;
    using Core.Generation;
    using Generators;
    using NUnit.Framework;
    using SimpleProxy.UnitOfWork;

    /// <summary>
    /// Verifies implementation details stay hidden while consumer-generated code retains its supported contracts
    /// </summary>
    public sealed class PublicApiTests
    {
        /// <summary>
        /// Verifies runtime, compiler and EF example implementation types are not exported
        /// </summary>
        [Test]
        public void Given_LibraryAssemblies_When_TypesInspected_Should_HideImplementationTypes()
        {
            var core = typeof(Proxy).Assembly;
            var unitOfWork = typeof(UnitOfWorkFactory).Assembly;
            Assert.That(core.GetType("SimpleProxy.Core.Contracts.ParameterContractAspect")!.IsNotPublic, Is.True);
            Assert.That(unitOfWork.GetType("SimpleProxy.UnitOfWork.DatabaseContext")!.IsNotPublic, Is.True);
            Assert.That(unitOfWork.GetType("SimpleProxy.UnitOfWork.User")!.IsNotPublic, Is.True);
            Assert.That(typeof(ProxyIncrementalGenerator).IsNotPublic, Is.True);
        }

        /// <summary>
        /// Verifies normal callers cannot access proxy storage, disposal plumbing or pipeline bookkeeping
        /// </summary>
        [Test]
        public void Given_ProxyInfrastructure_When_PublicMembersInspected_Should_HideBookkeeping()
        {
            const BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            foreach (var name in new[] { "GetPlan", "ThrowIfDisposed", "Dispose", "DisposeAsync" })
            {
                Assert.That(typeof(AspectScope).GetMethod(name, publicInstance), Is.Null, name);
            }

            Assert.That(typeof(AspectScope).GetProperty("Services", publicInstance), Is.Null);
            foreach (var name in new[] { "Site", "HasAsyncAspects", "HasTargetResultObservers" })
            {
                Assert.That(typeof(AspectPlan).GetProperty(name, publicInstance), Is.Null, name);
            }

            Assert.That(typeof(InvocationContext<,>).GetProperty("IsResultChanged", publicInstance), Is.Null);
        }

        /// <summary>
        /// Verifies generated proxies in another assembly can still name their required runtime types
        /// </summary>
        [Test]
        public void Given_GeneratedCodeContracts_When_TypesInspected_Should_RetainCrossAssemblyAccess()
        {
            foreach (var type in new[] { typeof(AopPipeline), typeof(AspectPlan), typeof(AspectScope), typeof(ArgumentValue), typeof(NoResult), typeof(GeneratedProxyRegistry<>), typeof(GeneratedProxyFactory<>) })
            {
                Assert.That(type.IsPublic, Is.True, type.FullName);
            }
        }
    }
}
