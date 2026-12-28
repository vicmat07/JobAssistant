using System.Text.Json.Serialization;
using JobAssistant.API;
using JobAssistant.Application;
using JobAssistant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<ProcessingOptions>(builder.Configuration.GetSection(ProcessingOptions.Name));
builder.Services.AddHostedService<WorkConsumer>();
builder.Services.AddHostedService<JobSearchScheduler>();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await app.Services.MigrateDatabaseAsync();
}

app.MapControllers();
app.UseHttpsRedirection();

await app.RunAsync();

// Makes the entry point visible to WebApplicationFactory in the integration tests.
public partial class Program;
