using System;

namespace BankApp.api.Domain.Entities
{
    public class Transfer
    {
        public string Id { get; set; } = null!;
        public string CustomerId { get; set; } = null!;
        public string FromAccountId { get; set; } = null!;
        public string BeneficiaryId { get; set; } = null!;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = null!;
        public string? Description { get; set; }
        public string Status { get; set; } = "PENDING";
        public string ClientRequestId { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
