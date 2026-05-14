using BankApp.api.Application.DTOs;
using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Repositories;
using BankApp.api.Infrastructure.Persistence;
using Dapper;
using System;
using System.Threading.Tasks;

namespace BankApp.api.Application.Services
{
    public class TransferService
    {
        private readonly ITransferRepository _transferRepo;
        private readonly IAccountRepository _accountRepo;
        private readonly IBeneficiaryRepository _benefRepo;
        private readonly DbConnectionFactory _factory;

        public TransferService(ITransferRepository transferRepo, IAccountRepository accountRepo, IBeneficiaryRepository benefRepo, DbConnectionFactory factory)
        {
            _transferRepo = transferRepo;
            _accountRepo = accountRepo;
            _benefRepo = benefRepo;
            _factory = factory;
        }

        public async Task<decimal> GetRemainingDailyLimitAsync(string fromAccountId, string currency)
        {
            if (string.IsNullOrWhiteSpace(fromAccountId)) throw new ArgumentException("FromAccountId required");
            currency = NormalizeCurrency(currency);
            decimal limit = currency == "BOB" ? 20000m : 3000m;
            var used = await _transferRepo.SumCompletedAmountForDayAsync(fromAccountId, currency, DateTime.Now.Date);
            var remaining = limit - used;
            return remaining < 0 ? 0 : remaining;
        }

        public async Task<decimal> GetUsedTodayAsync(string fromAccountId, string currency)
        {
            if (string.IsNullOrWhiteSpace(fromAccountId)) throw new ArgumentException("FromAccountId required");
            currency = NormalizeCurrency(currency);
            return await _transferRepo.SumCompletedAmountForDayAsync(fromAccountId, currency, DateTime.Now.Date);
        }

        public async Task<Transfer> CreateAsync(TransferCreateDto dto)
        {
            if (dto.Amount <= 0) throw new ArgumentException("Amount must be > 0");
            if (string.IsNullOrWhiteSpace(dto.CustomerId)) throw new ArgumentException("CustomerId required");
            if (string.IsNullOrWhiteSpace(dto.ClientRequestId)) throw new ArgumentException("ClientRequestId required");
            if (string.IsNullOrWhiteSpace(dto.FromAccountId)) throw new ArgumentException("FromAccountId required");
            if (string.IsNullOrWhiteSpace(dto.BeneficiaryId)) throw new ArgumentException("BeneficiaryId required");
            if (dto.Description?.Length > 140) throw new ArgumentException("Description max length is 140");

            dto.CustomerId = dto.CustomerId.Trim();
            dto.ClientRequestId = dto.ClientRequestId.Trim();
            dto.FromAccountId = dto.FromAccountId.Trim();
            dto.BeneficiaryId = dto.BeneficiaryId.Trim();
            dto.Currency = NormalizeCurrency(dto.Currency);
            dto.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            // idempotency check
            var existing = await _transferRepo.GetByClientRequestIdAsync(dto.CustomerId, dto.ClientRequestId);
            if (existing != null) return existing;

            var account = await _accountRepo.GetByIdAsync(dto.FromAccountId);
            if (account == null || account.CustomerId != dto.CustomerId) throw new KeyNotFoundException("From account not found or does not belong to customer");
            if (account.Currency != dto.Currency) throw new InvalidOperationException("Transfer currency must match source account currency");

            var beneficiary = await _benefRepo.GetByIdAsync(dto.BeneficiaryId);
            if (beneficiary == null || beneficiary.CustomerId != dto.CustomerId || !beneficiary.IsActive) throw new KeyNotFoundException("Beneficiary not found or inactive");
            if (beneficiary.Currency != dto.Currency) throw new InvalidOperationException("Transfer currency must match beneficiary currency");

            // limit check
            var today = DateTime.Now.Date;
            var sum = await _transferRepo.SumCompletedAmountForDayAsync(dto.FromAccountId, dto.Currency, today);
            decimal limit = dto.Currency == "BOB" ? 20000m : 3000m;
            if (sum + dto.Amount > limit) throw new InvalidOperationException($"Daily limit exceeded for {dto.Currency}");

            // create transfer in transaction: insert PENDING then update to COMPLETED
            using var conn = _factory.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                var transfer = new Transfer
                {
                    Id = Guid.NewGuid().ToString(),
                    CustomerId = dto.CustomerId,
                    FromAccountId = dto.FromAccountId,
                    BeneficiaryId = dto.BeneficiaryId,
                    Amount = dto.Amount,
                    Currency = dto.Currency,
                    Description = dto.Description,
                    Status = "PENDING",
                    ClientRequestId = dto.ClientRequestId,
                    CreatedAt = DateTime.UtcNow
                };

                await _transferRepo.CreateAsync(transfer, tx);

                // Re-check limits inside tx to avoid race
                var sumTx = await _transferRepo.SumCompletedAmountForDayAsync(dto.FromAccountId, dto.Currency, today, tx);
                if (sumTx + dto.Amount > limit)
                {
                    tx.Rollback();
                    throw new InvalidOperationException($"Daily limit exceeded for {dto.Currency}");
                }

                // Update to COMPLETED directly (could be separate update query; here we insert directly as COMPLETED for simplicity)
                var updateSql = "UPDATE transfers SET status = 'COMPLETED' WHERE id = @Id";
                await tx.Connection!.ExecuteAsync(updateSql, new { Id = transfer.Id }, tx);

                tx.Commit();
                transfer.Status = "COMPLETED";
                return transfer;
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }

        public async Task<Transfer?> GetByIdAsync(string id)
        {
            return await _transferRepo.GetByIdAsync(id);
        }

        public async Task<(IEnumerable<Transfer> Items, int Total)> GetByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status, int page, int pageSize)
        {
            if (string.IsNullOrWhiteSpace(customerId)) throw new ArgumentException("CustomerId required");
            if (page < 1) throw new ArgumentException("Page must be >= 1");
            if (pageSize < 1 || pageSize > 100) throw new ArgumentException("PageSize must be between 1 and 100");
            if (from.HasValue && to.HasValue && from > to) throw new ArgumentException("From date must be before To date");
            if (!string.IsNullOrWhiteSpace(status) && status != "PENDING" && status != "COMPLETED" && status != "REJECTED")
                throw new ArgumentException("Status must be PENDING, COMPLETED or REJECTED");

            var skip = (page - 1) * pageSize;
            var items = await _transferRepo.GetByFilterAsync(customerId, from, to, status, skip, pageSize);
            var total = await _transferRepo.CountByFilterAsync(customerId, from, to, status);
            return (items, total);
        }

        private static string NormalizeCurrency(string? currency)
        {
            var normalizedCurrency = currency?.Trim().ToUpperInvariant();
            if (normalizedCurrency != "BOB" && normalizedCurrency != "USD")
                throw new ArgumentException("Currency must be BOB or USD");

            return normalizedCurrency;
        }
    }
}
