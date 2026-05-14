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
    public class TransferServiceIdempotencyTests
    {
        [Fact]
        public async Task CreateAsync_WhenTransferExistsByClientRequestId_ReturnsExistingAndDoesNotCreate()
        {
            // Arrange
            var existing = new Transfer
            {
                Id = "t_existing_01",
                CustomerId = "cust_demo_01",
                FromAccountId = "acc_demo_bob_01",
                BeneficiaryId = "ben_demo_01",
                Amount = 100m,
                Currency = "BOB",
                Status = "COMPLETED",
                ClientRequestId = "crid-123",
                CreatedAt = DateTime.UtcNow
            };

            var transferRepoMock = new Mock<ITransferRepository>();
            transferRepoMock.Setup(r => r.GetByClientRequestIdAsync(existing.CustomerId, existing.ClientRequestId))
                .ReturnsAsync(existing);

            var accountRepoMock = new Mock<IAccountRepository>();
            var benefRepoMock = new Mock<IBeneficiaryRepository>();
            var configuration = new ConfigurationBuilder().Build();
            var factoryMock = new Mock<DbConnectionFactory>(configuration);

            var service = new TransferService(transferRepoMock.Object, accountRepoMock.Object, benefRepoMock.Object, factoryMock.Object);

            var dto = new TransferCreateDto
            {
                CustomerId = existing.CustomerId,
                ClientRequestId = existing.ClientRequestId,
                FromAccountId = existing.FromAccountId,
                BeneficiaryId = existing.BeneficiaryId,
                Amount = existing.Amount,
                Currency = existing.Currency,
                Description = "retry"
            };

            // Act
            var result = await service.CreateAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(existing.Id, result.Id);
            transferRepoMock.Verify(r => r.CreateAsync(It.IsAny<Transfer>(), It.IsAny<System.Data.IDbTransaction?>()), Times.Never);
            accountRepoMock.Verify(a => a.GetByIdAsync(It.IsAny<string>()), Times.Never);
            benefRepoMock.Verify(b => b.GetByIdAsync(It.IsAny<string>()), Times.Never);
        }
    }
}
