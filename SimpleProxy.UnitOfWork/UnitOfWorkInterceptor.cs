#nullable enable
namespace SimpleProxy.UnitOfWork
{
    using Core.Aop;
    using Microsoft.EntityFrameworkCore;
    using Interfaces;
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Supplies a registered context and saves only after successful target completion
    /// </summary>
    public sealed class UnitOfWorkInterceptor : AsyncMethodAspect
    {
        private const string ContextKey = "SimpleProxy.UnitOfWork.Context";
        private readonly IUnitOfWorkFactory Factory;

        /// <summary>
        /// Initializes context resolution from the actual dependency scope
        /// </summary>
        /// <param name="unitOfWorkFactory">Factory resolving container-owned contexts</param>
        public UnitOfWorkInterceptor(IUnitOfWorkFactory unitOfWorkFactory)
        {
            this.Factory = unitOfWorkFactory;
        }

        /// <inheritdoc/>
        public override bool RequiresAsynchronousOperation => false;

        /// <inheritdoc/>
        public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            var attribute = (UnitOfWorkAttribute)invocation.GetOwningAttribute()!;
            var position = invocation.GetParameterPosition(attribute.DbContextType);

            ValidatePosition(position);

            var context = invocation.GetParameterValue<DbContext?>(position) ?? this.Factory.Create(attribute.DbContextType);
            invocation.SetParameterValue(position, context);

            if (attribute.SaveChanges)
            {
                invocation.SetTemporaryData(ContextKey, context);
            }
        }

        /// <inheritdoc/>
        public override void After<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
        {
            if (invocation.GetTemporaryData(ContextKey) is DbContext context)
            {
                context.SaveChanges();
            }
        }

        /// <inheritdoc/>
        public override ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
        {
            var attribute = (UnitOfWorkAttribute)invocation.GetOwningAttribute()!;
            var position = invocation.GetParameterPosition(attribute.DbContextType);

            ValidatePosition(position);

            var context = invocation.GetParameterValue<DbContext?>(position) ?? this.Factory.Create(attribute.DbContextType);
            invocation.SetParameterValue(position, context);

            if (attribute.SaveChanges)
            {
                invocation.SetTemporaryData(ContextKey, context);
            }

            return ValueTask.CompletedTask;
        }

        /// <inheritdoc/>
        public override async ValueTask AfterAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
        {
            if (invocation.GetTemporaryData(ContextKey) is DbContext context)
            {
                await context.SaveChangesAsync(invocation.CancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Rejects methods missing the declared context parameter before target execution
        /// </summary>
        /// <param name="position">Matching parameter position or minus one</param>
        private static void ValidatePosition(int position)
        {
            if (position < 0)
            {
                throw new InvalidOperationException("The intercepted method must accept the DbContext type declared by UnitOfWorkAttribute");
            }
        }
    }
}
