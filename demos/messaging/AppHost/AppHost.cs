var builder = DistributedApplication.CreateBuilder(args);

var natsTransport = builder.AddNats("nats")
    .WithJetStream();

var pg = builder.AddPostgres("pg")
    .WithLifetime(ContainerLifetime.Persistent);

var dbOne = pg.AddDatabase("db-one");
var dbTwo = pg.AddDatabase("db-two");


var apiOne = builder.AddDotnetProject("one", "../ApiOne/ApiOne.csproj")
    .WithReference(dbOne)
    .WithReference(natsTransport)
    .WaitFor(natsTransport)
    .WaitFor(dbOne);


var apiTwo = builder.AddDotnetProject("two", "../ApiTwo/ApiTwo.csproj")
    .WithReference(dbTwo)
    .WithReference(natsTransport)
    .WaitFor(natsTransport)
    .WaitFor(apiOne) // apiOne creates the "PEOPLE" stream
    .WaitFor(dbTwo);

 builder.AddDotnetProject("listener", "../PlainListener/PlainListener.csproj")
    .WithExplicitStart()
    .WithReplicas(2)
    .WithReference(natsTransport)
    .WaitFor(natsTransport)
    
    .WaitFor(apiOne); // apiOne creates the "PEOPLE" stream


builder.AddDotnetProject("late-comer", "../LateComer/LateComer.csproj")
    .WithExplicitStart()
    .WithReference(natsTransport)
    .WaitFor(natsTransport)
    .WaitFor(apiOne); // apiOne creates the "PEOPLE" stream

builder.Build().Run();