using CoreBanking.Infrastructure.Data;
using CoreBanking.MigrationService;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile("/run/secrets/connection_strings", optional: true);

    

// Add service defaults
builder.AddServiceDefaults();

// Add DbContext
var connectionString = builder.Configuration.GetConnectionString("corebanking-db");
builder.Services.AddDbContext<CoreBankingDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.MigrationsAssembly(typeof(CoreBankingDbContext).Assembly.FullName)));

        Console.WriteLine(connectionString);


// Add hosted service
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();