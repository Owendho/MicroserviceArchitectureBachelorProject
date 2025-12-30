using MassTransit;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using Microsoft.EntityFrameworkCore;
using TrainingLogService.Persistance;

using System.Data.Entity;


var builder = WebApplication.CreateBuilder(args);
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
    //x.AddConsumer<TrainningLogConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host("rabbitmq");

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
    var db = scope.ServiceProvider.GetRequiredService<TrainingLogDbContext>();
    db.Database.Migrate();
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
