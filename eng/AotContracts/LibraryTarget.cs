namespace SimpleProxy.AotContracts
{
    using System;
    using Configuration;

    /// <summary>
    /// Supplies a target already visible while the library wrapper is generated
    /// </summary>
    public sealed class LibraryTarget : ILibraryContract
    {
        /// <inheritdoc/>
        public int Read() => 11;

        /// <summary>
        /// Constructs the library wrapper with a target declared by its consuming application
        /// </summary>
        /// <param name="target">Borrowed application implementation</param>
        /// <param name="services">Application aspect provider</param>
        /// <param name="configuration">Application aspect mappings</param>
        /// <returns>Library-generated wrapper using all registered metadata mappings</returns>
        public static ILibraryContract Wrap(ILibraryContract target, IServiceProvider services, SimpleProxyConfiguration configuration) => new LibraryContractAspect<ILibraryContract>(target, services, configuration);
    }
}
