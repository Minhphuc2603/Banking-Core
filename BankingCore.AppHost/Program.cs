using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder .AddPostgres("postgres") 
    .WithImageTag("latest") 
    .WithVolume("corebanking-db", "/var/lib/postgresql/data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgWeb(rbuider => { rbuider.WithImageTag("latest"); });
 var corebankingDb = postgres.AddDatabase("corebanking-db", "corebanking");



 var migrationService = builder.AddProject<Projects.CoreBanking_MigrationService>("corebanking-migration-service")
 .WithReference(corebankingDb)
 .WaitFor(corebankingDb);

var api = builder
    .AddProject<Projects.BankingCore_API>("bankingcore-api")
    .WithReference(corebankingDb).WaitFor(postgres).WaitForCompletion(migrationService);


builder.Build().Run();
