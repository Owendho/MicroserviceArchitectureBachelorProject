using IqniterMicroservice.Contracts.CompensatingCommands;
using MassTransit;
using MassTransit.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using StatisticsService;
using StatisticsService.Consumers;
using StatisticsService.DataModels;
using StatisticsService.Interfaces;
using StatisticsService.Persistance;
using StatisticsService.Repository;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("StatisticsDb");


// Add services to the container.
builder.Services.AddDbContext<StatisticsDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register the repository
builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
//builder.Services.AddScoped<IMessageProducer, RabbitMqProducer>();

builder.Services.AddMassTransit(x =>
{
    x.DisableUsageTelemetry(); // Add this line// disables usage telemetry
    // Add the consumer
    x.AddConsumer<HeartsMessageConsumer>();
    x.AddConsumer<UpdateStatisticsMViewConsumer>();
    x.AddConsumer<CompensatingStatisticsMViewConsumer>();

    //CompensatingStatisticsCommand


    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host(rabbitHost); //prevously "rabbitmq"

        cfg.ReceiveEndpoint("statistics-heart-queue", e =>
        {
            e.PrefetchCount = 16;
            e.ConfigureConsumer<HeartsMessageConsumer>(context);
        }); // Correctly closes ReceiveEndpoint

        // Combined queue for statistics service operations
        cfg.ReceiveEndpoint("statistics-service", e =>
        {
            // By putting both here, MassTransit handles the routing 
            // of different message types to the correct consumer automatically.
            e.ConfigureConsumer<UpdateStatisticsMViewConsumer>(context);
            e.ConfigureConsumer<CompensatingStatisticsMViewConsumer>(context);
        });



        cfg.ConfigureEndpoints(context);
    }); // Correctly closes UsingRabbitMq
}); // Correctly closes AddMassTransit

builder.Services.AddOptions<MassTransitHostOptions>()
    .Configure(options =>
    {
        options.WaitUntilStarted = true;
    });


var serviceName = "StatisticsService";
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

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<StatisticsDbContext>();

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
        var context = services.GetRequiredService<StatisticsDbContext>();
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

//app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
