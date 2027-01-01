namespace SimpleProxy.AotContracts
{
    using Core.Generation;

    /// <summary>
    /// Roots a library-generated wrapper before application implementations are available
    /// </summary>
    [GenerateProxy("LibraryContract")]
    public interface ILibraryContract
    {
        /// <summary>
        /// Reads a value from the selected concrete implementation
        /// </summary>
        /// <returns>Implementation identity</returns>
        int Read();
    }
}
