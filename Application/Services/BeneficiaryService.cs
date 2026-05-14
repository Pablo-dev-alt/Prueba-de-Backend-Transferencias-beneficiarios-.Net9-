using BankApp.api.Application.DTOs;
using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankApp.api.Application.Services
{
    public class BeneficiaryService
    {
        private readonly IBeneficiaryRepository _repo;

        public BeneficiaryService(IBeneficiaryRepository repo)
        {
            _repo = repo;
        }

        public async Task<Beneficiary> CreateAsync(BeneficiaryCreateDto dto)
        {
            Validate(dto.CustomerId, dto.Alias, dto.BankCode, dto.AccountNumber, dto.Currency);

            var ben = new Beneficiary
            {
                Id = Guid.NewGuid().ToString(),
                CustomerId = dto.CustomerId.Trim(),
                Alias = dto.Alias.Trim(),
                BankCode = dto.BankCode.Trim().ToUpperInvariant(),
                AccountNumber = dto.AccountNumber.Trim(),
                Currency = dto.Currency.Trim().ToUpperInvariant(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _repo.CreateAsync(ben);
            return ben;
        }

        public async Task<Beneficiary?> GetByIdAsync(string id) => await _repo.GetByIdAsync(id);

        public async Task<IEnumerable<Beneficiary>> GetByCustomerAsync(string customerId) => await _repo.GetByCustomerAsync(customerId);

        public async Task UpdateAsync(string id, BeneficiaryUpdateDto dto)
        {
            Validate(null, dto.Alias, dto.BankCode, dto.AccountNumber, dto.Currency);

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Beneficiary not found");
            // optimistic concurrency: check updatedAt
            if (dto.UpdatedAt != default && existing.UpdatedAt != dto.UpdatedAt)
                throw new Application.Exceptions.ConcurrencyException("updatedAt does not match");

            existing.Alias = dto.Alias.Trim();
            existing.BankCode = dto.BankCode.Trim().ToUpperInvariant();
            existing.AccountNumber = dto.AccountNumber.Trim();
            existing.Currency = dto.Currency.Trim().ToUpperInvariant();
            existing.UpdatedAt = DateTime.UtcNow;
            var rows = await _repo.UpdateAsync(existing, dto.UpdatedAt != default ? dto.UpdatedAt : (DateTime?)null);
            if (rows == 0 && dto.UpdatedAt != default)
                throw new Application.Exceptions.ConcurrencyException("updatedAt conflict");
        }

        public async Task SoftDeleteAsync(string id)
        {
            var existing = await _repo.GetByIdAsync(id);
            if (existing == null) throw new KeyNotFoundException("Beneficiary not found");
            await _repo.SoftDeleteAsync(id);
        }

        private static void Validate(string? customerId, string? alias, string? bankCode, string? accountNumber, string? currency)
        {
            if (customerId != null && string.IsNullOrWhiteSpace(customerId))
                throw new ArgumentException("CustomerId required");
            if (string.IsNullOrWhiteSpace(alias) || alias.Trim().Length > 30)
                throw new ArgumentException("Alias required (max 30)");
            if (string.IsNullOrWhiteSpace(bankCode) || bankCode.Trim().Length > 10)
                throw new ArgumentException("BankCode required (max 10)");
            if (string.IsNullOrWhiteSpace(accountNumber) || accountNumber.Trim().Length > 20)
                throw new ArgumentException("AccountNumber required (max 20)");

            var normalizedCurrency = currency?.Trim().ToUpperInvariant();
            if (normalizedCurrency != "BOB" && normalizedCurrency != "USD")
                throw new ArgumentException("Currency must be BOB or USD");
        }
    }
}
