using BankApp.api.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankApp.api.Infrastructure.Repositories
{
    public interface IBeneficiaryRepository
    {
        Task<Beneficiary?> GetByIdAsync(string id);
        Task<IEnumerable<Beneficiary>> GetByCustomerAsync(string customerId);
        Task<int> CreateAsync(Beneficiary beneficiary);
        Task<int> UpdateAsync(Beneficiary beneficiary, DateTime? expectedUpdatedAt = null);
        Task<int> SoftDeleteAsync(string id);
    }
}
