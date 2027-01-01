namespace SimpleProxy.Benchmarks.Workloads
{
    /// <summary>
    /// Defines 8 business operations in addition to inherited operations
    /// </summary>
    public interface IMediumBusinessService : ISmallBusinessService
    {
        /// <summary>
        /// Calculates the invoicetotal value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetInvoiceTotal(int customerId);

        /// <summary>
        /// Calculates the openorders value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetOpenOrders(int customerId);

        /// <summary>
        /// Calculates the discount value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetDiscount(int customerId);

        /// <summary>
        /// Calculates the loyaltypoints value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetLoyaltyPoints(int customerId);

        /// <summary>
        /// Calculates the tax value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetTax(int customerId);

        /// <summary>
        /// Calculates the shipping value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetShipping(int customerId);

        /// <summary>
        /// Calculates the payments value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetPayments(int customerId);

        /// <summary>
        /// Calculates the risk value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetRisk(int customerId);

    }
}
