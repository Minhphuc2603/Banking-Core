namespace CoreBanking.Infrastructure.Entity;

public enum TransactionType
{
    Deposit = 1,
    Withdraw = 2,    
    TransferTo = 3,
    TransferFrom = 4
}

public class Transaction
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public DateTime DateUtc { get; set; } = DateTime.UtcNow;
    public Account? Account { get; set; }
}