namespace PackageConsumer
{
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Verifies registered context injection without requiring a database provider
    /// </summary>
    internal sealed class ProbeDbContext : DbContext
    {
        /// <summary>
        /// Initializes an unused context whose lifetime belongs to the test scope
        /// </summary>
        public ProbeDbContext() : base(new DbContextOptionsBuilder<ProbeDbContext>().Options)
        {
        }
    }
}
