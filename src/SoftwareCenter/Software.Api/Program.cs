using Marten;
using Software.Api.Licenses;
using Software.Api.OpenApi;
using Software.Api.Staff;
using Software.Api.Vendors;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // don't write null
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
});

builder.AddServiceDefaults(); // ServiceDefaults Extension
builder.Services.AddSingleton<TimeProvider>(sp => TimeProvider.System);
builder.Services.AddScoped<ILookupRequestingUsers, HttpContextRequestingUserLookup>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddValidation(); // This is to enable the validation attributes for minimal APIs
builder.Services.AddProblemDetails();

builder.Services.Configure<RouteOptions>(options =>
{
    options.SetParameterPolicy<StaffNumberConstraint>("staff-number");
});
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    // Keep the token's own claim names ("sub", "role"), instead of mapping them to long URIs.
    options.RequireHttpsMetadata = false; // don't add this yet
    options.MapInboundClaims = false;
    options.TokenValidationParameters.NameClaimType = "sub"; // What User.Identity.Name reads
    options.TokenValidationParameters.RoleClaimType = "role"; // What RequireRole checks
});
builder.Services.AddCors(options => options.AddDefaultPolicy(pol => pol.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("ETag", "Location")));
builder.Services.AddAuthorizationBuilder().AddPolicy("SoftwareCenterManager", policy =>
{
    policy.RequireRole("SoftwareCenter");
    policy.RequireRole("Manager");
});

var connectionString = builder.Configuration.GetConnectionString("software") ?? throw new Exception("No Connection String");

builder.Services.AddMarten(options =>
{
    options.Connection(connectionString);
    // add an IDocumentStore to the "services collection", and a "singleton" service to manage connections.

}).UseLightweightSessions();
// appsetting.json

// Add services to the container.


// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(config =>
{
    config.AddDocumentTransformer<SoftwareApiDocumentTransformer>();
    config.AddOperationTransformer<AuthorizeOperationTransformer>();
    config.AddSchemaTransformer<SoftwareVersionTransformer>();
});
    

// Above this line is host and service configuration - can't do that after you build the app.
var app = builder.Build();
app.MapDefaultEndpoints(); // ServiceDefaults - this is mostly health checks.

// Configure the HTTP request pipeline.
if (app.Environment.EnvironmentName == "Staging")
{

}
if (app.Environment.IsDevelopment()) // Look at an environment variable called ASPNETCORE_ENVIRONMENT to equal "Development"
{
    app.MapOpenApi(); // GET /openapi/v1.json 
    app.UseCors();
}


    app.MapVendorEndpoints();

app.UseHttpsRedirection(); // If a request comes in using http, redirect them back to https. Turn off HTTP.

app.UseAuthentication(); // Determining identity
app.UseAuthorization(); // Given an identity, who is allowed to do what?
app.MapStaffEndpoints();
app.MapLicenseEndpoints();
app.MapControllers(); // Need to have the builder.Services.AddController() above, this uses reflection to create your routes.
// GET /status = StatusController Then call GetTheStatus and return to the user-agent whatever that returns.
app.Run(); // It is up and running, waiting for someone to call. 
