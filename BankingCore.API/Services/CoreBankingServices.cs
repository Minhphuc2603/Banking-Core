using CoreBanking.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace BankingCore.API.Services
{
    public class CoreBankingServices(ILogger<CoreBankingServices> logger, CoreBankingDbContext dbContext)
    {
        public CoreBankingDbContext DbContext { get; } = dbContext;
        public ILogger<CoreBankingServices> Logger => logger;
    }
}