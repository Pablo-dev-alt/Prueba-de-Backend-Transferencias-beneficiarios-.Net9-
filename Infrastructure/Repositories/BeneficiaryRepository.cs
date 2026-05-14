using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Persistence;
using Dapper;
using System.Data;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BankApp.api.Infrastructure.Repositories
{
    public class BeneficiaryRepository : IBeneficiaryRepository
    {
        private readonly DbConnectionFactory _factory;

        public BeneficiaryRepository(DbConnectionFactory factory)
        {
            _factory = factory;
        }

        public async Task<int> CreateAsync(Beneficiary beneficiary)
        {
            using var conn = _factory.CreateConnection();
            var sql = @"INSERT INTO beneficiaries (id, customer_id, alias, bank_code, account_number, currency, is_active, created_at, updated_at)
                        VALUES (@Id, @CustomerId, @Alias, @BankCode, @AccountNumber, @Currency, @IsActive, @CreatedAt, @UpdatedAt)";
            return await conn.ExecuteAsync(sql, beneficiary);
        }

        public async Task<Beneficiary?> GetByIdAsync(string id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT * FROM beneficiaries WHERE id = @Id";
            return await conn.QueryFirstOrDefaultAsync<Beneficiary>(sql, new { Id = id });
        }

        public async Task<IEnumerable<Beneficiary>> GetByCustomerAsync(string customerId)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT * FROM beneficiaries WHERE customer_id = @CustomerId";
            return await conn.QueryAsync<Beneficiary>(sql, new { CustomerId = customerId });
        }

        public async Task<int> SoftDeleteAsync(string id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "UPDATE beneficiaries SET is_active = FALSE, updated_at = NOW() WHERE id = @Id";
            return await conn.ExecuteAsync(sql, new { Id = id });
        }

        public async Task<int> UpdateAsync(Beneficiary beneficiary)
        {
            using var conn = _factory.CreateConnection();
            var sql = @"UPDATE beneficiaries SET alias=@Alias, bank_code=@BankCode, account_number=@AccountNumber, currency=@Currency, updated_at=@UpdatedAt
                        WHERE id=@Id";
            return await conn.ExecuteAsync(sql, beneficiary);
        }

        public async Task<int> UpdateAsync(Beneficiary beneficiary, DateTime? expectedUpdatedAt = null)
        {
            using var conn = _factory.CreateConnection();
            string sql;
            if (expectedUpdatedAt != null)
            {
                sql = @"UPDATE beneficiaries SET alias=@Alias, bank_code=@BankCode, account_number=@AccountNumber, currency=@Currency, updated_at=@UpdatedAt
                        WHERE id=@Id AND updated_at = @ExpectedUpdatedAt";
                return await conn.ExecuteAsync(sql, new { beneficiary.Alias, beneficiary.BankCode, beneficiary.AccountNumber, beneficiary.Currency, beneficiary.UpdatedAt, beneficiary.Id, ExpectedUpdatedAt = expectedUpdatedAt });
            }
            else
            {
                sql = @"UPDATE beneficiaries SET alias=@Alias, bank_code=@BankCode, account_number=@AccountNumber, currency=@Currency, updated_at=@UpdatedAt
                        WHERE id=@Id";
                return await conn.ExecuteAsync(sql, beneficiary);
            }
        }
    }
}
