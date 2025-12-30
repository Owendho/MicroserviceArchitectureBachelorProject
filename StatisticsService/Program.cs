using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using StatisticsService;
using StatisticsService.Consumers;
using StatisticsService.DataModels;
using StatisticsService.Interfaces;
using StatisticsService.Persistance;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("StatisticsDb");


// Add services to the container.
builder.Services.AddDbContext<StatisticsDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
//builder.Services.AddScoped<IMessageProducer, RabbitMqProducer>();

builder.Services.AddMassTransit(x =>
{
    // Add the consumer
    x.AddConsumer<HeartsMessageConsumer>();
    x.AddConsumer<UpdateStatisticsMViewConsumer>();


    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMqConf:Host"] ?? "localhost";
        cfg.Host("rabbitmq");

        cfg.ReceiveEndpoint("statistics-heart-queue", e =>
        {
            e.PrefetchCount = 16;
            e.ConfigureConsumer<HeartsMessageConsumer>(context);
        }); // Correctly closes ReceiveEndpoint

        cfg.ReceiveEndpoint("statistics-service", e =>
        {
            e.ConfigureConsumer<UpdateStatisticsMViewConsumer>(context);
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
    var db = scope.ServiceProvider.GetRequiredService<StatisticsDbContext>();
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
