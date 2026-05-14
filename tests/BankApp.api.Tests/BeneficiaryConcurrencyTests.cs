using BankApp.api.Application.DTOs;
using BankApp.api.Application.Exceptions;
using BankApp.api.Application.Services;
using BankApp.api.Domain.Entities;
using BankApp.api.Infrastructure.Repositories;
using Moq;
using System;
using System.Threading.Tasks;
using Xunit;

namespace BankApp.api.Tests
{
    public class BeneficiaryConcurrencyTests
    {
        [Fact]
        public async Task UpdateAsync_WhenUpdatedAtMismatch_ThrowsConcurrencyException()
        {
            // Arrange
            var repoMock = new Mock<IBeneficiaryRepository>();
            var existing = new Beneficiary
            {
                Id = "ben1",
                CustomerId = "cust_demo_01",
                Alias = "Old",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow
            };

            repoMock.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);

            var service = new BeneficiaryService(repoMock.Object);

            var dto = new BeneficiaryUpdateDto
            {
                Alias = "New",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                UpdatedAt = existing.UpdatedAt.AddSeconds(-10) // different
            };

            // Act & Assert
            await Assert.ThrowsAsync<ConcurrencyException>(() => service.UpdateAsync(existing.Id, dto));
        }

        [Fact]
        public async Task UpdateAsync_WhenRepositoryUpdateAffectsZero_ThrowsConcurrencyException()
        {
            // Arrange
            var repoMock = new Mock<IBeneficiaryRepository>();
            var existing = new Beneficiary
            {
                Id = "ben2",
                CustomerId = "cust_demo_01",
                Alias = "Old",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow
            };

            repoMock.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
            // Simulate update returning 0 rows (concurrent change)
            repoMock.Setup(r => r.UpdateAsync(It.IsAny<Beneficiary>(), existing.UpdatedAt)).ReturnsAsync(0);

            var service = new BeneficiaryService(repoMock.Object);

            var dto = new BeneficiaryUpdateDto
            {
                Alias = "New",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                UpdatedAt = existing.UpdatedAt
            };

            // Act & Assert
            await Assert.ThrowsAsync<ConcurrencyException>(() => service.UpdateAsync(existing.Id, dto));
        }

        [Fact]
        public async Task UpdateAsync_WhenMatchesAndUpdateSucceeds_DoesNotThrow()
        {
            var repoMock = new Mock<IBeneficiaryRepository>();
            var existing = new Beneficiary
            {
                Id = "ben3",
                CustomerId = "cust_demo_01",
                Alias = "Old",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow
            };
            var expectedUpdatedAt = existing.UpdatedAt;

            repoMock.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
            repoMock.Setup(r => r.UpdateAsync(It.IsAny<Beneficiary>(), expectedUpdatedAt)).ReturnsAsync(1);

            var service = new BeneficiaryService(repoMock.Object);

            var dto = new BeneficiaryUpdateDto
            {
                Alias = "New",
                BankCode = "BISA",
                AccountNumber = "123",
                Currency = "BOB",
                UpdatedAt = expectedUpdatedAt
            };

            await service.UpdateAsync(existing.Id, dto);
            // no exception means success
            repoMock.Verify(r => r.UpdateAsync(It.IsAny<Beneficiary>(), expectedUpdatedAt), Times.Once);
        }
    }
}
