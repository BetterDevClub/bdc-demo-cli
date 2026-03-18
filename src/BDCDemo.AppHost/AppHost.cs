var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddSqlServer("sqlserver")
    .AddDatabase("sqldb");

var api = builder.AddProject<Projects.BDCDemo_Api>("api")
    .WithReference(sqlServer)
    .WaitFor(sqlServer);

var web = builder.AddProject<Projects.BDCDemo_Web>("web")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
