using Microsoft.EntityFrameworkCore;
using TrainingSaga;
using MassTransit;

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
        cfg.Host("rabbitmq");

        // This automatically sets up the endpoints for the Saga
        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TrainingSagaDbContext>();
    // This will apply any pending migrations to the Docker DB on startup
    db.Database.Migrate();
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
