namespace SimpleProxy.UnitOfWork
{
    using System;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Interfaces;

    /// <summary>
    /// Resolves registered EF Core contexts without creating another provider or database
    /// </summary>
    public class UnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly IServiceProvider Services;

        /// <summary>
        /// Initializes context resolution with the current service provider
        /// </summary>
        /// <param name="services">Provider owning the context lifetime</param>
        public UnitOfWorkFactory(IServiceProvider services)
        {
            this.Services = services;
        }

        /// <inheritdoc/>
        public TDbContextType Create<TDbContextType>() where TDbContextType : DbContext
        {
            return (TDbContextType)this.Create(typeof(TDbContextType));
        }

        /// <inheritdoc/>
        public DbContext Create(Type dbContextType)
        {
            ArgumentNullException.ThrowIfNull(dbContextType);

            if (!typeof(DbContext).IsAssignableFrom(dbContextType))
            {
                throw new ArgumentException("The registered type must derive from DbContext", nameof(dbContextType));
            }

            return (DbContext)this.Services.GetRequiredService(dbContextType);
        }
    }
}
