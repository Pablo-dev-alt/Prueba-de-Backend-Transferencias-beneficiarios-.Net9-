using System;

namespace BankApp.api.Application.DTOs
{
    public class BeneficiaryDto
    {
        public string Id { get; set; } = null!;
        public string CustomerId { get; set; } = null!;
        public string Alias { get; set; } = null!;
        public string BankCode { get; set; } = null!;
        public string AccountNumber { get; set; } = null!;
        public string Currency { get; set; } = null!;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
