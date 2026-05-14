using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BankApp.api.Application.DTOs;
using Xunit;

namespace BankApp.api.Tests.Integration;

public sealed class ApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public async Task Swagger_WhenDevelopmentEnvironment_ReturnsOk()
    {
        await using var factory = new BankAppApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Beneficiaries_CreateListUpdateAndDelete_ReturnExpectedResponses()
    {
        await using var factory = new BankAppApiFactory();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/v1/beneficiaries", new BeneficiaryCreateDto
        {
            CustomerId = "cust_demo_01",
            Alias = "Proveedor",
            BankCode = "bisa",
            AccountNumber = "456789123",
            Currency = "bob"
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await ReadJsonAsync<BeneficiaryResponse>(createResponse);
        Assert.Equal("Proveedor", created.Alias);
        Assert.Equal("BISA", created.BankCode);
        Assert.Equal("BOB", created.Currency);
        Assert.True(created.IsActive);

        var list = await client.GetFromJsonAsync<List<BeneficiaryResponse>>(
            "/api/v1/beneficiaries?customerId=cust_demo_01",
            JsonOptions);
        Assert.Contains(list!, item => item.Id == created.Id);

        var updateResponse = await client.PutAsJsonAsync($"/api/v1/beneficiaries/{created.Id}", new BeneficiaryUpdateDto
        {
            Alias = "Proveedor Principal",
            BankCode = "BNB",
            AccountNumber = "456789123",
            Currency = "BOB",
            UpdatedAt = created.UpdatedAt
        });
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var deleteResponse = await client.DeleteAsync($"/api/v1/beneficiaries/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var detail = await client.GetFromJsonAsync<BeneficiaryResponse>(
            $"/api/v1/beneficiaries/{created.Id}",
            JsonOptions);
        Assert.False(detail!.IsActive);
    }

    [Fact]
    public async Task Transfers_WhenClientRequestIdAlreadyExists_ReturnsPreviousTransfer()
    {
        await using var factory = new BankAppApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/transfers", new TransferCreateDto
        {
            CustomerId = "cust_demo_01",
            ClientRequestId = "idem-001",
            FromAccountId = "acc_demo_bob_01",
            BeneficiaryId = "ben_demo_01",
            Amount = 150m,
            Currency = "BOB",
            Description = "Retry"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var transfer = await ReadJsonAsync<TransferResponse>(response);
        Assert.Equal("transfer_existing_01", transfer.Id);
        Assert.Equal("idem-001", transfer.ClientRequestId);
        Assert.Equal("COMPLETED", transfer.Status);
    }

    [Fact]
    public async Task Transfers_WhenDailyLimitExceeded_ReturnsProblemDetails()
    {
        await using var factory = new BankAppApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/transfers", new TransferCreateDto
        {
            CustomerId = "cust_demo_01",
            ClientRequestId = "limit-001",
            FromAccountId = "acc_demo_bob_01",
            BeneficiaryId = "ben_demo_01",
            Amount = 100m,
            Currency = "BOB",
            Description = "Should exceed"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await ReadJsonAsync<ProblemResponse>(response);
        Assert.Contains("Daily limit exceeded", problem.Detail);
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return value ?? throw new InvalidOperationException("Response body was empty.");
    }

    private sealed record BeneficiaryResponse(
        string Id,
        string CustomerId,
        string Alias,
        string BankCode,
        string AccountNumber,
        string Currency,
        bool IsActive,
        DateTime CreatedAt,
        DateTime UpdatedAt);

    private sealed record TransferResponse(
        string Id,
        string CustomerId,
        string FromAccountId,
        string BeneficiaryId,
        decimal Amount,
        string Currency,
        string? Description,
        string Status,
        string ClientRequestId,
        DateTime CreatedAt);

    private sealed record ProblemResponse(string Type, string Title, int Status, string Detail, string Instance);
}
