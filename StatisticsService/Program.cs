using Azure.Identity;
using IqniterMicroservice.Contracts.CompensatingCommands;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using StatisticsService;
using StatisticsService.Consumers;
using StatisticsService.DataModels;
using StatisticsService.Interfaces;
using StatisticsService.Persistance;
using StatisticsService.Repository;


var builder = WebApplication.CreateBuilder(args);

// --- Azure Key Vault Integration ---
if (!builder.Environment.IsDevelopment())
{
    var vaultName = builder.Configuration["KeyVaultName"];
    if (!string.IsNullOrEmpty(vaultName))
    {
        var vaultUri = new Uri($"https://{vaultName}.vault.azure.net/");
        builder.Configuration.AddAzureKeyVault(vaultUri, new DefaultAzureCredential());

        // Ensure the secret name "ConnectionStrings--SagaConnection" matches exactly what is in the Portal
        var secretValue = builder.Configuration["ConnectionStrings--StatisticsConnection"];
        if (!string.IsNullOrEmpty(secretValue))
        {
            builder.Configuration["ConnectionStrings:StatisticsDb"] = secretValue;
        }
    }
}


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
    // Add the consumer
    x.AddConsumer<HeartsMessageConsumer>();
    x.AddConsumer<UpdateStatisticsMViewConsumer>();
    x.AddConsumer<CompensatingStatisticsMViewConsumer>();

    //CompensatingStatisticsCommand


    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host(rabbitHost);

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


//Open telemetry metrics
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(options =>
        {
            // This is the internal AKS address of your OTel Collector
            options.Endpoint = new Uri("http://otel-collector.monitoring.svc.cluster.local:4317");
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
            await Task.Delay(2000);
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
