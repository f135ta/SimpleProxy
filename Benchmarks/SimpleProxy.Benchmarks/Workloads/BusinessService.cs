namespace SimpleProxy.Benchmarks.Workloads
{
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>
    /// Performs deterministic business computation with the same target across service shapes
    /// </summary>
    public sealed class BusinessService : ILargeBusinessService
    {
        /// <inheritdoc/>
        public int GetBalance(int customerId) => Compute(customerId, 17);

        /// <inheritdoc/>
        public int GetCredit(int customerId) => Compute(customerId, 18);

        /// <inheritdoc/>
        public Task<int> GetBalanceAsync(int customerId) => Task.FromResult(Compute(customerId, 19));

        /// <inheritdoc/>
        public ValueTask<int> GetCreditAsync(int customerId) => ValueTask.FromResult(Compute(customerId, 20));

        /// <inheritdoc/>
        public int GetInvoiceTotal(int customerId) => Compute(customerId, 21);

        /// <inheritdoc/>
        public int GetOpenOrders(int customerId) => Compute(customerId, 22);

        /// <inheritdoc/>
        public int GetDiscount(int customerId) => Compute(customerId, 23);

        /// <inheritdoc/>
        public int GetLoyaltyPoints(int customerId) => Compute(customerId, 24);

        /// <inheritdoc/>
        public int GetTax(int customerId) => Compute(customerId, 25);

        /// <inheritdoc/>
        public int GetShipping(int customerId) => Compute(customerId, 26);

        /// <inheritdoc/>
        public int GetPayments(int customerId) => Compute(customerId, 27);

        /// <inheritdoc/>
        public int GetRisk(int customerId) => Compute(customerId, 28);

        /// <inheritdoc/>
        public int GetRefunds(int customerId) => Compute(customerId, 29);

        /// <inheritdoc/>
        public int GetReservations(int customerId) => Compute(customerId, 30);

        /// <inheritdoc/>
        public int GetAvailableStock(int customerId) => Compute(customerId, 31);

        /// <inheritdoc/>
        public int GetPendingOrders(int customerId) => Compute(customerId, 32);

        /// <inheritdoc/>
        public int GetRevenue(int customerId) => Compute(customerId, 33);

        /// <inheritdoc/>
        public int GetMargin(int customerId) => Compute(customerId, 34);

        /// <inheritdoc/>
        public int GetForecast(int customerId) => Compute(customerId, 35);

        /// <inheritdoc/>
        public int GetCapacity(int customerId) => Compute(customerId, 36);

        /// <inheritdoc/>
        public int GetBacklog(int customerId) => Compute(customerId, 37);

        /// <inheritdoc/>
        public int GetReturns(int customerId) => Compute(customerId, 38);

        /// <inheritdoc/>
        public int GetTurnover(int customerId) => Compute(customerId, 39);

        /// <inheritdoc/>
        public int GetExposure(int customerId) => Compute(customerId, 40);

        /// <inheritdoc/>
        public int GetSettlement(int customerId) => Compute(customerId, 41);

        /// <inheritdoc/>
        public int GetAllocation(int customerId) => Compute(customerId, 42);

        /// <inheritdoc/>
        public int GetOutstanding(int customerId) => Compute(customerId, 43);

        /// <inheritdoc/>
        public int GetLimit(int customerId) => Compute(customerId, 44);

        /// <inheritdoc/>
        public int GetUsage(int customerId) => Compute(customerId, 45);

        /// <inheritdoc/>
        public int GetAllowance(int customerId) => Compute(customerId, 46);

        /// <inheritdoc/>
        public int GetCommission(int customerId) => Compute(customerId, 47);

        /// <inheritdoc/>
        public int GetAdjustment(int customerId) => Compute(customerId, 48);

        /// <summary>
        /// Keeps target work visible while avoiding allocation and external I/O noise
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <param name="salt">Operation-specific input</param>
        /// <returns>Nonnegative calculated value</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Compute(int customerId, int salt)
        {
            var value = customerId ^ salt;
            for (var index = 0; index < 12; index++)
            {
                value = unchecked((value * 16777619) ^ (value >> 7));
            }

            return value & 1023;
        }
    }
}
