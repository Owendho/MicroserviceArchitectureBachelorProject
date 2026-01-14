using MassTransit;
using MassTransit.Logging;
using MassTransit.Monitoring;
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
    x.DisableUsageTelemetry(); // Add this line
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

        // ADD THIS: Retry Policy
        cfg.UseMessageRetry(r =>
        {
            // Handle DB timeouts and concurrency issues specifically
            r.Incremental(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
        });

        // OPTIONAL: Add an "In-Memory Outbox" to prevent sending 
        // messages if the DB fails to save
        cfg.UseInMemoryOutbox(context);

        // This automatically sets up the endpoints for the Saga
        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddOptions<MassTransitHostOptions>()
    .Configure(options =>
    {
        options.WaitUntilStarted = true;
    });

var serviceName = "TrainingSaga";
var resourceBuilder = ResourceBuilder.CreateDefault()
    .AddService(serviceName)
    .AddTelemetrySdk(); // This adds the SDK version you see in your logs

//Open telemetry metrics
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
    .SetResourceBuilder(resourceBuilder)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation() // Essential for CPU/RAM during load tests
                                     // Use the internal MassTransit meter name
                                     //.AddMeter(InstrumentationOptions.MeterName)
        .AddMeter("*") // <--- This forces OTEL to grab EVERY meter it finds
        .AddMeter("MassTransit")
        .AddMeter("MassTransit.AspNetCore")

        .AddConsoleExporter() // <--- Add this temporarily

        .AddOtlpExporter((options, readerOptions) =>
        {
            var otelHost = builder.Configuration["OTEL_COLLECTOR_HOST"] ?? "otel-collector";
            options.Endpoint = new Uri($"http://{otelHost}:4317");
            options.Protocol = OtlpExportProtocol.Grpc;
            // This is the correct way to set the 5-second interval for METRICS
            readerOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 5000;
        }))
    // --- ADD THIS SECTION BELOW ---
    .WithTracing(tracing => tracing
        .SetResourceBuilder(resourceBuilder)
        .AddSource("MassTransit") // This is the "secret sauce" for auditability
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        //.AddEntityFrameworkCoreInstrumentation() // Optional: Proves if DB is the bottleneck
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
