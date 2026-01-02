using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using TrainingSaga;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("TrainingsagaDb");


builder.Services.AddDbContext<TrainingSagaDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// Add services to the container.

// 2. Add MassTransit Configuration
builder.Services.AddMassTransit(x =>
{
    // Register the State Machine and its persistence
    x.AddSagaStateMachine<TrainingSagaStateMachine, TrainingSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ExistingDbContext<TrainingSagaDbContext>();
            r.UseSqlServer();
        });



    // Configure the RabbitMQ Transport
    x.UsingRabbitMq((context, cfg) =>
    {
        // "rabbitmq" is the service name in your docker-compose
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host(rabbitHost); //prevously "rabbitmq"

        // This automatically sets up the endpoints for the Saga
        cfg.ConfigureEndpoints(context);
    });
});

//Open telemetry metrics
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(options =>
        {
            var otelHost = builder.Configuration["OTEL_COLLECTOR_HOST"] ?? "otel-collector";
            options.Endpoint = new Uri($"http://{otelHost}:4317");
            options.Protocol = OtlpExportProtocol.Grpc;
        }))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation() // Captures incoming HTTP requests
        .AddHttpClientInstrumentation() // Captures outgoing HTTP calls
        .AddSource("MassTransit")       // IMPORTANT: Captures RabbitMQ messages & Sagas
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("TrainingLogService"))
        .AddOtlpExporter(options =>
        {
            var otelHost = builder.Configuration["OTEL_COLLECTOR_HOST"] ?? "otel-collector";
            options.Endpoint = new Uri($"http://{otelHost}:4317");
            options.Protocol = OtlpExportProtocol.Grpc;
        }));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<TrainingSagaDbContext>();

        // 1. Wait/Retry logic (Optional but helpful for Docker)
        // Ensure the SQL Server is actually ready to accept commands
        var canConnect = context.Database.CanConnect();

        // 2. Apply Migrations
        // Migrate() handles both creation and updates. 
        // If it still fails, the DB might be in a "Partial" state.
        int retries = 5;
        while (retries > 0)
        {
            if (context.Database.CanConnect()) break;
            await Task.Delay(15000);
            retries--;
        }
        context.Database.Migrate();
    }
    catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 1801)
    {
        // Error 1801 is "Database already exists". 
        // If we hit this, we can safely ignore the create error and just try to migrate.
        var context = services.GetRequiredService<TrainingSagaDbContext>();
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database.");
        throw;
    }
}
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
