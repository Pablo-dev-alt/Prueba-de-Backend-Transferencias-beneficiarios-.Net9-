using System;

namespace BankApp.api.Domain.Entities
{
    public class Account
    {
        public string Id { get; set; } = null!;
        public string CustomerId { get; set; } = null!;
        public string Currency { get; set; } = null!; // BOB | USD
        public decimal AvailableBalance { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
