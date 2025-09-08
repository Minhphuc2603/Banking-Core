namespace BankingCore.API.Apis;
using BankingCore.API.Models;           // PaginationRequest
using Microsoft.AspNetCore.Mvc;         // [AsParameters]
using Asp.Versioning.Builder;  
using CoreBanking.API.Services;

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
        v1.MapPut("/accounts/{id:guid}/deposit", DepositAccount);
        v1.MapPut("/accounts/{id:guid}/withdraw", WithdrawAccount);
        v1.MapPut("/accounts/{id:guid}/transfer", TransferAccount);

        return builder;
    }
    private static async Task GetCustomers(
        [AsParameters] CoreBankingServices services,
        [AsParameters] PaginationRequest pagination
    )
    {
        throw new NotImplementedException();
    }
    private static async Task CreateCustomer(HttpContext context)
    {
        throw new NotImplementedException();
    }
    private static async Task GetAccounts([AsParameters] PaginationRequest pagination)
    {
        throw new NotImplementedException();
    }
    private static async Task CreateAccount(HttpContext context)
    {
        throw new NotImplementedException();
    }
    private static async Task DepositAccount(Guid id)
    {
        throw new NotImplementedException();
    }
    private static async Task WithdrawAccount(Guid id)
    {
        throw new NotImplementedException();
    }
    private static async Task TransferAccount(Guid id)
    {
        throw new NotImplementedException();
    }
}