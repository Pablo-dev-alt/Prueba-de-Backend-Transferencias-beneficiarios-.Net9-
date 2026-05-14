using System;

namespace BankApp.api.Application.DTOs
{
    public class TransferCreateDto
    {
        public string CustomerId { get; set; } = null!;
        public string ClientRequestId { get; set; } = null!;
        public string FromAccountId { get; set; } = null!;
        public string BeneficiaryId { get; set; } = null!;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = null!; // BOB | USD
        public string? Description { get; set; }
    }
}
