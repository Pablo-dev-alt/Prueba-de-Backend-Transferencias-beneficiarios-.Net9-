using BankApp.api.Domain.Entities;
using System.Threading.Tasks;

namespace BankApp.api.Infrastructure.Repositories
{
    public interface IAccountRepository
    {
        Task<Account?> GetByIdAsync(string id);
    }
}
