using AccountService.Persistance;
using Azure.Identity;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;

var builder = WebApplication.CreateBuilder(args);
// --- Azure Key Vault Integration ---
if (!builder.Environment.IsDevelopment())
{
    var vaultName = builder.Configuration["KeyVaultName"];
    if (!string.IsNullOrEmpty(vaultName))
    {
        var vaultUri = new Uri($"https://{vaultName}.vault.azure.net/");
        builder.Configuration.AddAzureKeyVault(vaultUri, new DefaultAzureCredential());

        // FIX: Map Account-specific secret
        var secretValue = builder.Configuration["ConnectionStrings--AccountConnection"];
        if (!string.IsNullOrEmpty(secretValue))
        {
            builder.Configuration["ConnectionStrings:AccountDb"] = secretValue;
        }
    }
}

// This now works for both local (AccountDb in JSON) and cloud (mapped secret)
var connectionString = builder.Configuration.GetConnectionString("AccountDb");

builder.Services.AddDbContext<AccountDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<AccountService.AccountService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddMassTransit(x =>
{
    // Add the consumer we created above
    //x.AddConsumer<TrainningLogConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host(rabbitHost);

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
            await Task.Delay(2000);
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

app.UseAuthorization();

app.MapControllers();

app.Run();
