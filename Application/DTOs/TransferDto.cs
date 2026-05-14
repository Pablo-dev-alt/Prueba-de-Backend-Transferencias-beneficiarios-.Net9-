using System;

namespace BankApp.api.Application.DTOs
{
    public class TransferDto
    {
        public string Id { get; set; } = null!;
        public string CustomerId { get; set; } = null!;
        public string FromAccountId { get; set; } = null!;
        public string BeneficiaryId { get; set; } = null!;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = null!;
        public string? Description { get; set; }
        public string Status { get; set; } = null!;
        public string ClientRequestId { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
