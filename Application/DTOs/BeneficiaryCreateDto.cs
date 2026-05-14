using System;

namespace BankApp.api.Application.DTOs
{
    public class BeneficiaryCreateDto
    {
        public string CustomerId { get; set; } = null!;
        public string Alias { get; set; } = null!;
        public string BankCode { get; set; } = null!;
        public string AccountNumber { get; set; } = null!;
        public string Currency { get; set; } = null!; // BOB | USD
    }
}
