namespace SimpleProxy.UnitOfWork
{
    using System;
    using Attributes;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Supplies a registered context and optionally saves after successful target completion
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnitOfWorkAttribute : MethodInterceptionAttribute
    {
        /// <summary>
        /// Initializes a concrete context injection contract
        /// </summary>
        /// <param name="dbContextType">Registered context type accepted by the operation</param>
        public UnitOfWorkAttribute(Type dbContextType)
        {
            ArgumentNullException.ThrowIfNull(dbContextType);

            if (!typeof(DbContext).IsAssignableFrom(dbContextType) || dbContextType.ContainsGenericParameters)
            {
                throw new ArgumentException("The declared type must be a closed DbContext type", nameof(dbContextType));
            }

            this.DbContextType = dbContextType;
        }

        /// <summary>
        /// Gets the registered context type
        /// </summary>
        public Type DbContextType { get; }

        /// <summary>
        /// Gets or sets whether successful completion saves changes using the operation's synchronous or asynchronous shape
        /// </summary>
        public bool SaveChanges { get; set; }

    }
}
