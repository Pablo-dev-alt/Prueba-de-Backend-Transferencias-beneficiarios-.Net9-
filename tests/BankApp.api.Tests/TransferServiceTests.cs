using BankApp.api.Application.DTOs;
using BankApp.api.Application.Services;
using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Persistence;
using BankApp.api.Infrastructure.Repositories;
using Moq;
using System;
using System.Threading.Tasks;
using Xunit;

namespace BankApp.api.Tests
{
    public class TransferServiceTests
    {
        [Fact]
        public async Task CreateAsync_InvalidAmount_ThrowsArgumentException()
        {
            var transferRepo = new Mock<ITransferRepository>();
            var accountRepo = new Mock<IAccountRepository>();
            var benefRepo = new Mock<IBeneficiaryRepository>();
            var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
            var factory = new Mock<DbConnectionFactory>(configuration);

            var service = new TransferService(transferRepo.Object, accountRepo.Object, benefRepo.Object, factory.Object);

            var dto = new TransferCreateDto
            {
                CustomerId = "cust_demo_01",
                ClientRequestId = Guid.NewGuid().ToString(),
                FromAccountId = "acc_demo_bob_01",
                BeneficiaryId = "ben_demo_01",
                Amount = 0,
                Currency = "BOB"
            };

            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(dto));
        }
    }
}
