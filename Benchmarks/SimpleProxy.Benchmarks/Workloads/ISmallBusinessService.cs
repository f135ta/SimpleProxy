namespace SimpleProxy.Benchmarks.Workloads
{
    using System.Threading.Tasks;

    /// <summary>
    /// Defines 4 business operations
    /// </summary>
    public interface ISmallBusinessService
    {
        /// <summary>
        /// Calculates the balance value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetBalance(int customerId);

        /// <summary>
        /// Calculates the credit value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetCredit(int customerId);

        /// <summary>
        /// Calculates the balance value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        Task<int> GetBalanceAsync(int customerId);

        /// <summary>
        /// Calculates the credit value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        ValueTask<int> GetCreditAsync(int customerId);

    }
}
