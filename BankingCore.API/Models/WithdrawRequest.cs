namespace BankingCore.API.Models;

public sealed class WithdrawRequest
{
    public Guid AccountId { get; set; }
    public decimal Amount { get; set; }
}
