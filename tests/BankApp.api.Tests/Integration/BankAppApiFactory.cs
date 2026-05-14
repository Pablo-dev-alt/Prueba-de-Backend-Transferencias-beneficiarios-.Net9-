using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace BankApp.api.Tests.Integration;

internal sealed class BankAppApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAccountRepository>();
            services.RemoveAll<IBeneficiaryRepository>();
            services.RemoveAll<ITransferRepository>();

            services.AddSingleton<IntegrationDataStore>();
            services.AddScoped<IAccountRepository, InMemoryAccountRepository>();
            services.AddScoped<IBeneficiaryRepository, InMemoryBeneficiaryRepository>();
            services.AddScoped<ITransferRepository, InMemoryTransferRepository>();
        });
    }
}

internal sealed class IntegrationDataStore
{
    public Dictionary<string, Account> Accounts { get; } = new()
    {
        ["acc_demo_bob_01"] = new Account
        {
            Id = "acc_demo_bob_01",
            CustomerId = "cust_demo_01",
            Currency = "BOB",
            AvailableBalance = 50000m,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        },
        ["acc_demo_usd_01"] = new Account
        {
            Id = "acc_demo_usd_01",
            CustomerId = "cust_demo_01",
            Currency = "USD",
            AvailableBalance = 10000m,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        }
    };

    public Dictionary<string, Beneficiary> Beneficiaries { get; } = new()
    {
        ["ben_demo_01"] = new Beneficiary
        {
            Id = "ben_demo_01",
            CustomerId = "cust_demo_01",
            Alias = "Juan Perez",
            BankCode = "BISA",
            AccountNumber = "1234567890",
            Currency = "BOB",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        }
    };

    public Dictionary<string, Transfer> Transfers { get; } = new()
    {
        ["transfer_existing_01"] = new Transfer
        {
            Id = "transfer_existing_01",
            CustomerId = "cust_demo_01",
            FromAccountId = "acc_demo_bob_01",
            BeneficiaryId = "ben_demo_01",
            Amount = 150m,
            Currency = "BOB",
            Description = "Retry safe transfer",
            Status = "COMPLETED",
            ClientRequestId = "idem-001",
            CreatedAt = DateTime.UtcNow
        }
    };
}

internal sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly IntegrationDataStore _store;

    public InMemoryAccountRepository(IntegrationDataStore store)
    {
        _store = store;
    }

    public Task<Account?> GetByIdAsync(string id)
    {
        _store.Accounts.TryGetValue(id, out var account);
        return Task.FromResult(account);
    }
}

internal sealed class InMemoryBeneficiaryRepository : IBeneficiaryRepository
{
    private readonly IntegrationDataStore _store;

    public InMemoryBeneficiaryRepository(IntegrationDataStore store)
    {
        _store = store;
    }

    public Task<int> CreateAsync(Beneficiary beneficiary)
    {
        _store.Beneficiaries[beneficiary.Id] = Clone(beneficiary);
        return Task.FromResult(1);
    }

    public Task<Beneficiary?> GetByIdAsync(string id)
    {
        _store.Beneficiaries.TryGetValue(id, out var beneficiary);
        return Task.FromResult(beneficiary is null ? null : Clone(beneficiary));
    }

    public Task<IEnumerable<Beneficiary>> GetByCustomerAsync(string customerId)
    {
        var beneficiaries = _store.Beneficiaries.Values
            .Where(beneficiary => beneficiary.CustomerId == customerId)
            .Select(Clone);

        return Task.FromResult<IEnumerable<Beneficiary>>(beneficiaries);
    }

    public Task<int> SoftDeleteAsync(string id)
    {
        if (!_store.Beneficiaries.TryGetValue(id, out var beneficiary))
        {
            return Task.FromResult(0);
        }

        beneficiary.IsActive = false;
        beneficiary.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult(1);
    }

    public Task<int> UpdateAsync(Beneficiary beneficiary, DateTime? expectedUpdatedAt = null)
    {
        if (!_store.Beneficiaries.TryGetValue(beneficiary.Id, out var existing))
        {
            return Task.FromResult(0);
        }

        if (expectedUpdatedAt.HasValue && existing.UpdatedAt != expectedUpdatedAt.Value)
        {
            return Task.FromResult(0);
        }

        _store.Beneficiaries[beneficiary.Id] = Clone(beneficiary);
        return Task.FromResult(1);
    }

    private static Beneficiary Clone(Beneficiary beneficiary)
    {
        return new Beneficiary
        {
            Id = beneficiary.Id,
            CustomerId = beneficiary.CustomerId,
            Alias = beneficiary.Alias,
            BankCode = beneficiary.BankCode,
            AccountNumber = beneficiary.AccountNumber,
            Currency = beneficiary.Currency,
            IsActive = beneficiary.IsActive,
            CreatedAt = beneficiary.CreatedAt,
            UpdatedAt = beneficiary.UpdatedAt
        };
    }
}

internal sealed class InMemoryTransferRepository : ITransferRepository
{
    private readonly IntegrationDataStore _store;

    public InMemoryTransferRepository(IntegrationDataStore store)
    {
        _store = store;
    }

    public Task<int> CreateAsync(Transfer transfer, IDbTransaction? tx = null)
    {
        _store.Transfers[transfer.Id] = transfer;
        return Task.FromResult(1);
    }

    public Task<int> CountByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status)
    {
        return Task.FromResult(Filter(customerId, from, to, status).Count());
    }

    public Task<Transfer?> GetByClientRequestIdAsync(string customerId, string clientRequestId)
    {
        var transfer = _store.Transfers.Values.FirstOrDefault(item =>
            item.CustomerId == customerId && item.ClientRequestId == clientRequestId);

        return Task.FromResult(transfer);
    }

    public Task<IEnumerable<Transfer>> GetByFilterAsync(string customerId, DateTime? from, DateTime? to, string? status, int skip, int take)
    {
        var transfers = Filter(customerId, from, to, status)
            .OrderByDescending(transfer => transfer.CreatedAt)
            .Skip(skip)
            .Take(take);

        return Task.FromResult<IEnumerable<Transfer>>(transfers);
    }

    public Task<Transfer?> GetByIdAsync(string id)
    {
        _store.Transfers.TryGetValue(id, out var transfer);
        return Task.FromResult(transfer);
    }

    public Task<decimal> SumCompletedAmountForDayAsync(string fromAccountId, string currency, DateTime day, IDbTransaction? tx = null)
    {
        if (fromAccountId == "acc_demo_bob_01" && currency == "BOB")
        {
            return Task.FromResult(19950m);
        }

        return Task.FromResult(0m);
    }

    private IEnumerable<Transfer> Filter(string customerId, DateTime? from, DateTime? to, string? status)
    {
        return _store.Transfers.Values.Where(transfer =>
            transfer.CustomerId == customerId &&
            (!from.HasValue || transfer.CreatedAt >= from.Value) &&
            (!to.HasValue || transfer.CreatedAt <= to.Value) &&
            (string.IsNullOrWhiteSpace(status) || transfer.Status == status));
    }
}
