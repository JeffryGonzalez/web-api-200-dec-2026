using Issues;
using Issues.Catalog;
using Issues.Reports;
using JasperFx;
using JasperFx.CodeGeneration;
using NATS.Client.JetStream.Models;
using Polecat;
using Wolverine;
using Wolverine.Nats;
using Wolverine.Polecat;

// What's wrong with people's software. So far it only knows what software there is.
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.CritterStackDefaults(critters =>
{
    critters.Development.GeneratedCodeMode = TypeLoadMode.Dynamic;
    critters.Production.GeneratedCodeMode = TypeLoadMode.Static; // written ahead
    critters.Production.AssertAllPreGeneratedTypesExist = true; // and if it wasn't, don't start
});

builder.UseWolverine(opts =>
{
    // Otherwise it guesses, and under test it can guess the test project and find no handlers.
    opts.ApplicationAssembly = typeof(Title).Assembly;

    opts.UseNats(builder.Configuration.GetConnectionString("nats") ?? throw new Exception("No connection string for nats"))
        .AutoProvision()
        .UseJetStream(_ => { }); // the streams are in nats-data/streams

    // What software there is (.norn/externals/raw.githubusercontent.com/hypertheory-labs/software-center/titles.md), from the start, so an empty database fills itself.
    // WHY DefaultIncomingMessage: the sender names its own type in a header, and that name is theirs, not ours.
    // Whatever arrives here is a Title.
    opts.ListenToNatsSubject("software-center.titles.>")
        .UseJetStream("SOFTWARE-CENTER-TITLES", "help-desk-issues")
        .DeliverFrom(ConsumerConfigDeliverPolicy.All)
        .DefaultIncomingMessage<Title>();
    // help-desk.issues.{id}	HELP-DESK-ISSUES

    opts.PublishMessagesToNatsSubject<ReportForSoftwareCenter>(m => $"help-desk.issues.{m.Id}").UseJetStream("HELP-DESK-ISSUES");
    opts.Policies.AutoApplyTransactions();
    opts.Policies.UseDurableInboxOnAllListeners();
});

builder.Services.AddPolecat(opts =>
    {
        opts.Connection(builder.Configuration.GetConnectionString("issues-db") ?? throw new Exception("No connection string for issues-db"));
    })
    .ApplyAllDatabaseChangesOnStartup()
    .IntegrateWithWolverine();

var app = builder.Build();
app.MapDefaultEndpoints();
app.MapCatalogEndpoints();
app.MapReportEndpoints();
return await app.RunJasperFxCommands(args);

public record ReportForSoftwareCenter
{
    public Guid Id { get; set; }
    public Guid TitleId { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
    public string ReportedBy { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsVip { get; set; } = false;
}