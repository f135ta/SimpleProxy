namespace SimpleProxy.UnitOfWork.Interfaces
{
    using System;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Resolves container-owned contexts for intercepted units of work
    /// </summary>
    public interface IUnitOfWorkFactory
    {
        /// <summary>
        /// Resolves a registered context from the current service provider
        /// </summary>
        /// <typeparam name="TDbContextType">Registered context type</typeparam>
        /// <returns>Context owned by the current dependency injection scope</returns>
        TDbContextType Create<TDbContextType>() where TDbContextType : DbContext;

        /// <summary>
        /// Resolves a registered context selected by interception metadata
        /// </summary>
        /// <param name="dbContextType">Registered context type</param>
        /// <returns>Context owned by the current dependency injection scope</returns>
        /// <exception cref="ArgumentException">The supplied type is not a context</exception>
        DbContext Create(Type dbContextType);
    }
}
