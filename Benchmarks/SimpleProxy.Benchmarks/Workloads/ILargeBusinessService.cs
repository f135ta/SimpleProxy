namespace SimpleProxy.Benchmarks.Workloads
{
    /// <summary>
    /// Defines 20 business operations in addition to inherited operations
    /// </summary>
    public interface ILargeBusinessService : IMediumBusinessService
    {
        /// <summary>
        /// Calculates the refunds value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetRefunds(int customerId);

        /// <summary>
        /// Calculates the reservations value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetReservations(int customerId);

        /// <summary>
        /// Calculates the availablestock value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetAvailableStock(int customerId);

        /// <summary>
        /// Calculates the pendingorders value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetPendingOrders(int customerId);

        /// <summary>
        /// Calculates the revenue value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetRevenue(int customerId);

        /// <summary>
        /// Calculates the margin value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetMargin(int customerId);

        /// <summary>
        /// Calculates the forecast value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetForecast(int customerId);

        /// <summary>
        /// Calculates the capacity value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetCapacity(int customerId);

        /// <summary>
        /// Calculates the backlog value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetBacklog(int customerId);

        /// <summary>
        /// Calculates the returns value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetReturns(int customerId);

        /// <summary>
        /// Calculates the turnover value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetTurnover(int customerId);

        /// <summary>
        /// Calculates the exposure value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetExposure(int customerId);

        /// <summary>
        /// Calculates the settlement value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetSettlement(int customerId);

        /// <summary>
        /// Calculates the allocation value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetAllocation(int customerId);

        /// <summary>
        /// Calculates the outstanding value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetOutstanding(int customerId);

        /// <summary>
        /// Calculates the limit value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetLimit(int customerId);

        /// <summary>
        /// Calculates the usage value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetUsage(int customerId);

        /// <summary>
        /// Calculates the allowance value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetAllowance(int customerId);

        /// <summary>
        /// Calculates the commission value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetCommission(int customerId);

        /// <summary>
        /// Calculates the adjustment value for a customer
        /// </summary>
        /// <param name="customerId">Positive customer identifier</param>
        /// <returns>Calculated business value</returns>
        int GetAdjustment(int customerId);

    }
}
