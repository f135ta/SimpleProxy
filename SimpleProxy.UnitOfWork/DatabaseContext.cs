namespace SimpleProxy.UnitOfWork
{
    using Microsoft.EntityFrameworkCore;
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// Example Data Model
    /// </summary>
    internal sealed class DatabaseContext : DbContext
    {
        /// <summary>
        /// Gets or sets the users exposed by the example data model
        /// </summary>
        public DbSet<User> Users { get; set; }


        /// <inheritdoc />
        [RequiresUnreferencedCode("The example context uses EF Core model construction; provide a trim-compatible application context for trimmed deployment")]
        [RequiresDynamicCode("The example context uses EF Core model construction; provide a native-compatible application context for Native AOT")]
        public DatabaseContext(DbContextOptions options) : base(options)
        {
        }
    }
}
