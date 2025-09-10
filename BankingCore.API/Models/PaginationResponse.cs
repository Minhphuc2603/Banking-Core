namespace BankingCore.API.Models;

public class PaginationResponse<T>
{
    public required List<T> Data { get; set; }
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
