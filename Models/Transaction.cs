namespace Wallet.API.Models
{
    public class Transaction
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; } = "";
        public string? RechargeType { get; set; }
        public string? ReferenceId { get; set; }
        public string? Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
