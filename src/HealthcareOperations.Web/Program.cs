using Azure.Identity;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Azure.Cosmos;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId |
        ActivityTrackingOptions.SpanId |
        ActivityTrackingOptions.ParentId;
});
builder.Services.AddRazorPages();
builder.Services.Configure<CosmosDbOptions>(builder.Configuration.GetSection(CosmosDbOptions.SectionName));

var credential = new DefaultAzureCredential();
var cosmosEndpoint = builder.Configuration[$"{CosmosDbOptions.SectionName}:Endpoint"];
if (Uri.TryCreate(cosmosEndpoint, UriKind.Absolute, out var endpoint) && endpoint.Scheme == Uri.UriSchemeHttps)
{
    builder.Services.AddSingleton(new CosmosClient(endpoint.ToString(), credential, new CosmosClientOptions
    {
        ApplicationName = "HealthcareOperations.Web",
        ConnectionMode = ConnectionMode.Gateway,
        MaxRetryAttemptsOnRateLimitedRequests = 6,
        MaxRetryWaitTimeOnRateLimitedRequests = TimeSpan.FromSeconds(20),
        SerializerOptions = new CosmosSerializationOptions
        {
            PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
        }
    }));
    builder.Services.AddSingleton<ICareDataService, CosmosCareDataService>();
    builder.Services.AddHostedService<SyntheticDataSeeder>();
    builder.Services.AddHealthChecks()
        .AddCheck<CosmosReadinessHealthCheck>("cosmos-db", tags: ["ready"]);
}
else
{
    builder.Services.AddSingleton<ICareDataService, UnavailableCareDataService>();
    builder.Services.AddHealthChecks()
        .AddCheck<ConfigurationReadinessHealthCheck>("cosmos-db-configuration", tags: ["ready"]);
}

var applicationInsightsConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
if (!string.IsNullOrWhiteSpace(applicationInsightsConnectionString))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
    {
        options.ConnectionString = applicationInsightsConnectionString;
        options.Credential = credential;
    });
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseRouting();
app.Use(async (context, next) =>
{
    var correlationId = System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
    {
        await next(context);
    }
});

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

/// <summary>
/// Provides a public entry point for integration tests.
/// </summary>
public partial class Program;
