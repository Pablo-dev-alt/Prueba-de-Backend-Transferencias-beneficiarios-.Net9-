using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Persistence;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace BankApp.api.Infrastructure.Repositories
{
    public class TransferRepository : ITransferRepository
    {
        private readonly DbConnectionFactory _factory;

        public TransferRepository(DbConnectionFactory factory)
        {
            _factory = factory;
        }

        public async Task<Transfer?> GetByClientRequestIdAsync(string customerId, string clientRequestId)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT * FROM transfers WHERE customer_id=@CustomerId AND client_request_id=@ClientRequestId";
            return await conn.QueryFirstOrDefaultAsync<Transfer>(sql, new { CustomerId = customerId, ClientRequestId = clientRequestId });
        }

        public async Task<Transfer?> GetByIdAsync(string id)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT * FROM transfers WHERE id = @Id";
            return await conn.QueryFirstOrDefaultAsync<Transfer>(sql, new { Id = id });
        }

        public async Task<int> CreateAsync(Transfer transfer, IDbTransaction? tx = null)
        {
            var sql = @"INSERT INTO transfers (id, customer_id, from_account_id, beneficiary_id, amount, currency, description, status, client_request_id, created_at)
                        VALUES (@Id, @CustomerId, @FromAccountId, @BeneficiaryId, @Amount, @Currency, @Description, @Status, @ClientRequestId, @CreatedAt)";
            if (tx != null)
            {
                return await tx.Connection!.ExecuteAsync(sql, transfer, tx);
            }
            using var conn = _factory.CreateConnection();
            return await conn.ExecuteAsync(sql, transfer);
        }

        public async Task<IEnumerable<Transfer>> GetByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status, int skip, int take)
        {
            using var conn = _factory.CreateConnection();
            var sql = @"SELECT * FROM transfers WHERE customer_id=@CustomerId";
            if (from != null) sql += " AND created_at >= @From";
            if (to != null) sql += " AND created_at <= @To";
            if (!string.IsNullOrEmpty(status)) sql += " AND status = @Status";
            sql += " ORDER BY created_at DESC LIMIT @Skip, @Take";
            return await conn.QueryAsync<Transfer>(sql, new { CustomerId = customerId, From = from, To = to, Status = status, Skip = skip, Take = take });
        }

        public async Task<int> CountByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status)
        {
            using var conn = _factory.CreateConnection();
            var sql = "SELECT COUNT(1) FROM transfers WHERE customer_id = @CustomerId";
            if (from != null) sql += " AND created_at >= @From";
            if (to != null) sql += " AND created_at <= @To";
            if (!string.IsNullOrEmpty(status)) sql += " AND status = @Status";
            return await conn.ExecuteScalarAsync<int>(sql, new { CustomerId = customerId, From = from, To = to, Status = status });
        }

        public async Task<decimal> SumCompletedAmountForDayAsync(string fromAccountId, string currency, DateTime day, IDbTransaction? tx = null)
        {
            var start = new DateTime(day.Year, day.Month, day.Day, 0, 0, 0);
            var end = start.AddDays(1);
            var sql = @"SELECT COALESCE(SUM(amount),0) FROM transfers WHERE from_account_id=@FromAccountId AND currency=@Currency AND status='COMPLETED' AND created_at >= @Start AND created_at < @End";

            if (tx != null)
            {
                return await tx.Connection!.ExecuteScalarAsync<decimal>(sql, new { FromAccountId = fromAccountId, Currency = currency, Start = start, End = end }, tx);
            }

            using var conn = _factory.CreateConnection();
            return await conn.ExecuteScalarAsync<decimal>(sql, new { FromAccountId = fromAccountId, Currency = currency, Start = start, End = end });
        }
    }
}
