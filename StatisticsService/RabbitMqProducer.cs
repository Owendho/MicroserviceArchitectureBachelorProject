using RabbitMQ.Client;
using StatisticsService.Interfaces;
using System.Text;
using System.Text.Json;

namespace StatisticsService
{
    public class RabbitMqProducer : IMessageProducer
    {
        private readonly ConnectionFactory _factory;

        public RabbitMqProducer()
        {
            _factory = new ConnectionFactory { HostName = "localhost" };
        }

        public async Task SendMessageAsync<T>(T message, string queueName)
        {
            using var connection = await _factory.CreateConnectionAsync();
            using var channel = await connection.CreateChannelAsync();

            await channel.ExchangeDeclareAsync(exchange: "logs", type: ExchangeType.Fanout);
            await channel.QueueDeclareAsync(queue: queueName, durable: false, exclusive: false, autoDelete: false);

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            await channel.BasicPublishAsync(exchange: "logs", routingKey: queueName, body: body);
        }
    }
}
