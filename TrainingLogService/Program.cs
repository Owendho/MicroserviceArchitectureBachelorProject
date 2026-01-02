using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using System.Data.Entity;
using TrainingLogService.Consumers;
using TrainingLogService.Persistance;
using Azure.Identity;
using Azure.Extensions.AspNetCore.Configuration.Secrets;


var builder = WebApplication.CreateBuilder(args);
// --- Azure Key Vault Integration ---
if (!builder.Environment.IsDevelopment())
{
    // 1. Get the vault name from environment variables (set in your AKS YAML)
    var vaultName = builder.Configuration["KeyVaultName"];

    if (!string.IsNullOrEmpty(vaultName))
    {
        var vaultUri = new Uri($"https://{vaultName}.vault.azure.net/");

        // 2. Connect to Key Vault using Managed Identity (DefaultAzureCredential)
        builder.Configuration.AddAzureKeyVault(vaultUri, new DefaultAzureCredential());

        // 3. Map your unique secret to the "TraininglogDb" key
        var secretValue = builder.Configuration["ConnectionStrings--TrainingLogConnection"];
        if (!string.IsNullOrEmpty(secretValue))
        {
            builder.Configuration["ConnectionStrings:TraininglogDb"] = secretValue;
        }
    }
}

var connectionString = builder.Configuration.GetConnectionString("TraininglogDb");

// Add services to the container.
builder.Services.AddDbContext<TrainingLogDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<TrainingLogService.TrainingLogService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddMassTransit(x =>
{
    // Add the consumer we created above
    x.AddConsumer<UpdatedUserHealthConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host(rabbitHost);

        cfg.ReceiveEndpoint("traininglog-service", e =>
        {
            e.ConfigureConsumer<UpdatedUserHealthConsumer>(context);
        });

        // Automatically configures endpoints for all consumers
        cfg.ConfigureEndpoints(context); //automatic way


    });
});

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
        var context = services.GetRequiredService<TrainingLogDbContext>();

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
        var context = services.GetRequiredService<TrainingLogDbContext>();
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
