using System.Text.Json.Serialization;
using JobAssistant.API.Common;
using JobAssistant.API.Features.Accounts;
using JobAssistant.API.Features.JobSearches;
using JobAssistant.Application;
using JobAssistant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddTelemetry();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddBearerToken());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAccounts();
builder.Services.Configure<ProcessingOptions>(builder.Configuration.GetSection(ProcessingOptions.Name));
builder.Services.AddHostedService<WorkConsumer>();
builder.Services.AddHostedService<JobSearchScheduler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAccounts();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.Services.MigrateDatabaseAsync();
}

app.MapAccounts();
app.MapControllers().RequireAuthorization();

await app.RunAsync();

// Makes the entry point visible to WebApplicationFactory in the integration tests.
public partial class Program;
