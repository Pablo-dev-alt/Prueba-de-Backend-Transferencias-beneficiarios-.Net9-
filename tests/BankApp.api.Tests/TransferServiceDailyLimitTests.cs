using BankApp.api.Application.DTOs;
using BankApp.api.Application.Services;
using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Persistence;
using BankApp.api.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Moq;
using System;
using System.Threading.Tasks;
using Xunit;

namespace BankApp.api.Tests
{
    public class TransferServiceDailyLimitTests
    {
        [Fact]
        public async Task CreateAsync_WhenExceedsDailyLimit_ThrowsInvalidOperationException()
        {
            // Arrange
            var transferRepoMock = new Mock<ITransferRepository>();
            var accountRepoMock = new Mock<IAccountRepository>();
            var benefRepoMock = new Mock<IBeneficiaryRepository>();
            var configuration = new ConfigurationBuilder().Build();
            var factoryMock = new Mock<DbConnectionFactory>(configuration);

            // Idempotency returns null
            transferRepoMock.Setup(r => r.GetByClientRequestIdAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync((Transfer?)null);

            // Sum used today is close to limit
            transferRepoMock.Setup(r => r.SumCompletedAmountForDayAsync("acc_demo_bob_01", "BOB", It.IsAny<DateTime>(), It.IsAny<System.Data.IDbTransaction?>()))
                .ReturnsAsync(19950m);

            // Account exists and belongs to customer
            accountRepoMock.Setup(a => a.GetByIdAsync("acc_demo_bob_01"))
                .ReturnsAsync(new Account { Id = "acc_demo_bob_01", CustomerId = "cust_demo_01", Currency = "BOB" });

            // Beneficiary exists and active
            benefRepoMock.Setup(b => b.GetByIdAsync("ben_demo_01"))
                .ReturnsAsync(new Beneficiary { Id = "ben_demo_01", CustomerId = "cust_demo_01", IsActive = true });

            var service = new TransferService(transferRepoMock.Object, accountRepoMock.Object, benefRepoMock.Object, factoryMock.Object);

            var dto = new TransferCreateDto
            {
                CustomerId = "cust_demo_01",
                ClientRequestId = Guid.NewGuid().ToString(),
                FromAccountId = "acc_demo_bob_01",
                BeneficiaryId = "ben_demo_01",
                Amount = 100m,
                Currency = "BOB",
            };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(dto));
        }
    }
}
