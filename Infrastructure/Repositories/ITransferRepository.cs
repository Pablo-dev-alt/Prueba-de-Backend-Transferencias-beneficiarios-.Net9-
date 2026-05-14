using BankApp.api.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankApp.api.Infrastructure.Repositories
{
    public interface ITransferRepository
    {
        Task<Transfer?> GetByClientRequestIdAsync(string customerId, string clientRequestId);
        Task<Transfer?> GetByIdAsync(string id);
        Task<int> CreateAsync(Transfer transfer, System.Data.IDbTransaction? tx = null);
        Task<IEnumerable<Transfer>> GetByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status, int skip, int take);
        Task<int> CountByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status);
        Task<decimal> SumCompletedAmountForDayAsync(string fromAccountId, string currency, DateTime day, System.Data.IDbTransaction? tx = null);
    }
}
