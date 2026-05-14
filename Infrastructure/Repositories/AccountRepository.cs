using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Persistence;
using Dapper;
using System.Threading.Tasks;

namespace BankApp.api.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly DbConnectionFactory _factory;

        public AccountRepository(DbConnectionFactory factory)
        {
            _factory = factory;
        }

        public async Task<Account?> GetByIdAsync(string id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT * FROM accounts WHERE id = @Id";
            return await conn.QueryFirstOrDefaultAsync<Account>(sql, new { Id = id });
        }
    }
}
