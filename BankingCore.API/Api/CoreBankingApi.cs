namespace BankingCore.API.Apis;
using BankingCore.API.Models;           // PaginationRequest
using Microsoft.AspNetCore.Mvc;         // [AsParameters]
using Asp.Versioning.Builder;  
using BankingCore.API.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using CoreBanking.Infrastructure.Entity;
using Microsoft.EntityFrameworkCore;

public static class CoreBankingApi
{
    public static IEndpointRouteBuilder MapCoreBankingApi(this IEndpointRouteBuilder builder)
    {

        var vApi =builder.NewVersionedApi("CoreBanking");
        var v1 = vApi.MapGroup("api/v{version:apiVersion}/banking").HasApiVersion(1,0);
      
        v1.MapGet("/customers", GetCustomers);
        v1.MapPost("/customers", CreateCustomer);

        v1.MapGet("/accounts", GetAccounts);
        v1.MapPost("/accounts", CreateAccount);
        v1.MapGet("/accounts/{id:guid}", GetAccountByCustomerId);
        v1.MapPut("/accounts/{id:guid}/deposit", DepositAccount);
        v1.MapPut("/accounts/{id:guid}/withdraw", WithdrawAccount);
        v1.MapGet("/accounts/transfer", TransferAccountByNumber);
        v1.MapPut("/accounts/transfer", TransferAccount);

        return builder;
    }
    #region Customers

    private static async Task<Ok<PaginationResponse<Customer>>> GetCustomers(
        [FromServices] CoreBankingServices services,
        [AsParameters] PaginationRequest pagination
    )
    {
        var totalCustomers = await services.DbContext.Customers.CountAsync();

        var customers = await services.DbContext.Customers
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync();
        
        return TypedResults.Ok(new PaginationResponse<Customer>
        {
            Data = customers,
            Total = totalCustomers,
            Page = pagination.Page,
            PageSize = pagination.PageSize
        });
    }
    private static async Task<Results<Created<Customer>, BadRequest<string>>> CreateCustomer([FromServices] CoreBankingServices services,
     [FromBody] Customer customer)
    {   
        if(string.IsNullOrWhiteSpace(customer.Name)) {
            return TypedResults.BadRequest("Name is required");
        }
        if(customer.Id == Guid.Empty) {
            customer.Id = Guid.CreateVersion7();
        }
        await services.DbContext.Customers.AddAsync(customer);
        await services.DbContext.SaveChangesAsync();
        return TypedResults.Created($"/customers/{customer.Id}", customer);
    }
    #endregion
    
    #region Accounts

    private static async Task<Results<Ok<PaginationResponse<AccountDTO>>, NotFound<string>>> GetAccountByCustomerId([FromServices] CoreBankingServices services,
    Guid id , [AsParameters] PaginationRequest pagination)
    {
        var customer = await services.DbContext.Customers.FindAsync(id);
        if(customer == null)
        {   
            services.Logger.LogError("Customer not found");
            return TypedResults.NotFound("Customer not found");
        }
        var accounts = await services.DbContext.Accounts
        .Skip((pagination.Page - 1) * pagination.PageSize)
        .Take(pagination.PageSize)
        .Where(a => a.CustomerId == id)
        .Select(a => new AccountDTO
{
    Number = a.Number,
    Balance = a.Balance
})

        .ToListAsync();
        var totalAccounts = await services.DbContext.Accounts.CountAsync(a => a.CustomerId == id);
        return TypedResults.Ok(new PaginationResponse<AccountDTO>
        {
            Data = accounts,
            Total = totalAccounts,
            Page = pagination.Page,
            PageSize = pagination.PageSize
        });
        
    }
    private static async Task<Ok<PaginationResponse<Account>>> GetAccounts(
    [FromServices] CoreBankingServices services, 
    [AsParameters] PaginationRequest pagination, 
    Guid? customerId = null)
{
    // Tính tổng theo customerId nếu có, hoặc tổng toàn bộ
    var totalAccountsQuery = services.DbContext.Accounts.AsQueryable();
    if (customerId.HasValue)
        totalAccountsQuery = totalAccountsQuery.Where(a => a.CustomerId == customerId.Value);

    var totalAccounts = await totalAccountsQuery.CountAsync();

    // Lấy dữ liệu phân trang
    var accountsQuery = services.DbContext.Accounts.AsQueryable();
    if (customerId.HasValue)
        accountsQuery = accountsQuery.Where(a => a.CustomerId == customerId.Value);

    var accounts = await accountsQuery
        .Skip((pagination.Page - 1) * pagination.PageSize)
        .Take(pagination.PageSize)
        .ToListAsync();

    return TypedResults.Ok(new PaginationResponse<Account>
    {
        Data = accounts,
        Total = totalAccounts,
        Page = pagination.Page,
        PageSize = pagination.PageSize
    });
}

    private static async Task<Results<Created<Account>, BadRequest<string>>> CreateAccount([FromServices] CoreBankingServices services,
     [FromBody] Account account)
    {   
       
        if(account.CustomerId == Guid.Empty) {
            services.Logger.LogError("CustomerId is required");
            return TypedResults.BadRequest("CustomerId is required");
        }

        var customerExists = await services.DbContext.Customers.AnyAsync(c => c.Id == account.CustomerId);
        if (!customerExists)
        {
            services.Logger.LogError("CustomerId does not exist: {CustomerId}", account.CustomerId);
            return TypedResults.BadRequest("CustomerId does not exist");
        }

        if (account.Id == Guid.Empty)
        {
            account.Id = Guid.CreateVersion7();
        }
        if (string.IsNullOrWhiteSpace(account.Number))
        {
            account.Number = GenerateAccountNumber();
        }

        // Default starting balance
        if (account.Balance < 0)
        {
            account.Balance = 0;
        }

        await services.DbContext.Accounts.AddAsync(account);
        await services.DbContext.SaveChangesAsync();
        services.Logger.LogInformation("Account created successfully");
        return TypedResults.Created($"/accounts/{account.Id}", account);
    }
    
    
    private static string GenerateAccountNumber()
    {
        return Guid.NewGuid().ToString("N").Substring(0, 10);
    }
    #endregion
   
    #region Transactions
    private static async Task<Results<Ok<PaginationResponse<Transaction>>, BadRequest<string>, NotFound<string>>> TransferAccountByNumber([FromServices] CoreBankingServices services,
    [FromBody]  Account request ,[AsParameters] PaginationRequest pagination)
    {
        if(string.IsNullOrWhiteSpace(request.Number)) {
            services.Logger.LogError("Number is required");
            return TypedResults.BadRequest("Number is required");
        }
        var account = await services.DbContext.Accounts.SingleOrDefaultAsync(a => a.Number == request.Number);
        if (account == null)
{
    return TypedResults.BadRequest("Account not found");
}
        
        var transaction = await services.DbContext.Transactions.Where(t => t.AccountId == account.Id)

        .Skip((pagination.Page - 1) * pagination.PageSize)
        .Take(pagination.PageSize).ToListAsync();
        var totalTransactions = await services.DbContext.Transactions.CountAsync(t => t.AccountId == account.Id);
        if(transaction == null) {
            services.Logger.LogError("Transaction not found");
            return TypedResults.NotFound("Transaction not found");
        }
        return TypedResults.Ok(new PaginationResponse<Transaction>
        {
            Data = transaction,
            Total = totalTransactions,
            Page = pagination.Page,
            PageSize = pagination.PageSize
        });
    }
    private static async Task<Results<Ok<Account>, BadRequest<string>, NotFound<string>>> DepositAccount([FromServices] CoreBankingServices services,
     Guid id, DepositRequest request)
    {
     if(id == Guid.Empty) {
        services.Logger.LogError("Id is required");
        return TypedResults.BadRequest("Id is required");
     }
     if(request.Amount <= 0) {
        services.Logger.LogError("Amount is required");
        return TypedResults.BadRequest("Amount is required");
     }
     var account = await services.DbContext.Accounts.FindAsync(id);
     if (account == null){
        services.Logger.LogError("Account not found");
        return TypedResults.NotFound("Account not found");
     }
     account.Balance += request.Amount;
     try {
     services.DbContext.Transactions.Add(new Transaction{
        Id = Guid.CreateVersion7(),
        AccountId = id,
        Amount = request.Amount,
        Type = TransactionType.Deposit,
        DateUtc = DateTime.UtcNow
     });
     }
     catch (Exception ex) {
        services.Logger.LogError("Error adding transaction: {Error}", ex.Message);
        return TypedResults.BadRequest("Error adding transaction");
     }
     services.DbContext.Accounts.Update(account);
     await services.DbContext.SaveChangesAsync();
     services.Logger.LogInformation("Account deposited successfully");
     return TypedResults.Ok(account);
    }
    private static async Task<Results<Ok<Account>, BadRequest<string>, NotFound<string>>> WithdrawAccount([FromServices] CoreBankingServices services,
     Guid id, WithdrawRequest request)
    {
        if(id == Guid.Empty) {
            services.Logger.LogError("Id is required");
            return TypedResults.BadRequest("Id is required");
        }
        if(request.Amount <= 0) {
            services.Logger.LogError("Amount is required");
            return TypedResults.BadRequest("Amount is required");
        }
        var account = await services.DbContext.Accounts.FindAsync(id);
        if (account == null){
            services.Logger.LogError("Account not found");
            return TypedResults.NotFound("Account not found");
        }
        if(account.Balance < request.Amount) {
            services.Logger.LogError("Insufficient balance");
            return TypedResults.BadRequest("Insufficient balance");
        }
        account.Balance -= request.Amount;
        try {
        services.DbContext.Transactions.Add(new Transaction{
            Id = Guid.CreateVersion7(),
            AccountId = id,
            Amount = request.Amount,
            Type = TransactionType.Withdraw,
            DateUtc = DateTime.UtcNow
        });
        }
        catch (Exception ex) {
            services.Logger.LogError("Error adding transaction: {Error}", ex.Message);
            return TypedResults.BadRequest("Error adding transaction");
        }
        services.DbContext.Accounts.Update(account);
        await services.DbContext.SaveChangesAsync();
        services.Logger.LogInformation("Account withdrawn successfully");
        return TypedResults.Ok(account);
    }




    private static async Task<Results<Ok<Account>, BadRequest<string>, NotFound<string>>> TransferAccount(
    [FromServices] CoreBankingServices services,
    [FromBody] TransferRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FromAccountNumber))
            {
                services.Logger.LogError("FromAccountNumber is required");
                return TypedResults.BadRequest("FromAccountNumber is required");
            }

            if (string.IsNullOrWhiteSpace(request.ToAccountNumber))
            {
                services.Logger.LogError("ToAccountNumber is required");
                return TypedResults.BadRequest("ToAccountNumber is required");
            }
            if(request.Amount <= 0) {
                services.Logger.LogError("Amount is required");
                return TypedResults.BadRequest("amout is required");
            }
            var from = await services.DbContext.Accounts
            .SingleOrDefaultAsync(a => a.Number == request.FromAccountNumber);
            if (from is null) {
                services.Logger.LogError("From account not found");
                return TypedResults.NotFound("From account not found");
            }

            var to = await services.DbContext.Accounts
            .SingleOrDefaultAsync(a => a.Number == request.ToAccountNumber);
            if (to is null) {
                services.Logger.LogError("To account not found");
                return TypedResults.NotFound("To account not found");
            }
            if(from.Balance < request.Amount) {
                services.Logger.LogError("Insufficient balance");
                return TypedResults.BadRequest("Insufficient balance");
            }
            from.Balance -= request.Amount;
            to.Balance += request.Amount;
            try {
            services.DbContext.Transactions.Add(new Transaction{
                Id = Guid.CreateVersion7(),
                AccountId = from.Id,
                
                Amount = request.Amount,
                Type = TransactionType.TransferFrom,
                DateUtc = DateTime.UtcNow
            });
            }
            catch (Exception ex) {
                services.Logger.LogError("Error adding transaction: {Error}", ex.Message);
                return TypedResults.BadRequest("Error adding transaction");
            }
            services.DbContext.Accounts.Update(from);
            services.DbContext.Accounts.Update(to);
            services.DbContext.Transactions.Add(new Transaction{
                Id = Guid.CreateVersion7(),
                AccountId = to.Id,
                Amount = request.Amount,
                Type = TransactionType.TransferTo,
                DateUtc = DateTime.UtcNow
            });
            await services.DbContext.SaveChangesAsync();
            services.Logger.LogInformation("Account transferred successfully");
            return TypedResults.Ok(from);
        }
            #endregion
    }

