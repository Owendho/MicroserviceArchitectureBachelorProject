using AccountService.Persistance;
using MassTransit;
using MassTransit.Logging;
using MassTransit.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry.Exporter;
using OpenTelemetry.Extensions.Hosting;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);
var serviceName = "AccountService";
var resourceBuilder = ResourceBuilder.CreateDefault()
    .AddService(serviceName)
    .AddTelemetrySdk();

builder.Logging.AddOpenTelemetry(options =>
{
    options.SetResourceBuilder(resourceBuilder);
    options.IncludeFormattedMessage = true;
    options.IncludeScopes = true;
});
var connectionString = builder.Configuration.GetConnectionString("AccountDb");

// Add services to the container.

builder.Services.AddDbContext<AccountDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<AccountService.AccountService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddRequestTimeouts(options => {
    // The first parameter here is the "Key" or "Name" of the policy
    options.AddPolicy("Strict5Sec", TimeSpan.FromSeconds(5));
});

builder.Services.AddMassTransit(x =>
{
    x.DisableUsageTelemetry(); 

    
    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host("rabbitmq", h => {
            h.Username("guest");
            h.Password("guest");
            // Ensure the connection stays open rather than reconnecting
            h.PublisherConfirmation = true;

            // ADD THIS LINE BELOW:
            h.RequestedConnectionTimeout(TimeSpan.FromSeconds(5));
        });

        // Automatically configures endpoints for all consumers
        cfg.ConfigureEndpoints(context); //automatic way

        
        // If RabbitMQ is down, stop trying to send for 30 seconds
        cfg.UseCircuitBreaker(cb =>
        {
            cb.TrackingPeriod = TimeSpan.FromMinutes(1);
            cb.TripThreshold = 15; // Trip if 15% of messages fail
            cb.ActiveThreshold = 10; // Trip after 10 consecutive failures
            cb.ResetInterval = TimeSpan.FromSeconds(30);
        });

        //Global Retry Policy
        cfg.UseMessageRetry(r => r.Incremental(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)));

    });


});

builder.Services.AddOptions<MassTransitHostOptions>()
    .Configure(options =>
    {
        options.WaitUntilStarted = true;
        options.StartTimeout = TimeSpan.FromSeconds(30);
    });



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
        }))
    .WithLogging(logging => logging
        .AddOtlpExporter(options =>
        {
            var otelHost = builder.Configuration["OTEL_COLLECTOR_HOST"] ?? "otel-collector";
            options.Endpoint = new Uri($"http://{otelHost}:4317");
            options.Protocol = OtlpExportProtocol.Grpc;
        }));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AccountDbContext>();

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
        var context = services.GetRequiredService<AccountDbContext>();
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database.");
        throw;
    }
}
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRequestTimeouts();

app.UseAuthorization();



app.MapControllers();

app.Run();
