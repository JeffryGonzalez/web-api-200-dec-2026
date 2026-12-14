var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent);

var db = sql.AddDatabase("pizza-db");


//builder.AddProject<Projects.Pizza_Api>("pizza-api");
builder.AddDotnetProject("pizza-api", "../Pizza.Api/Pizza.Api.csproj")
    .WithReference(db)
    .WaitFor(db);

builder.Build().Run();
