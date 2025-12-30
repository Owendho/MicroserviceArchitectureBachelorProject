using MassTransit;
//using StatisticsService.Messages;
using IqniterMicroservice.Contracts.Messages;

namespace StatisticsService.Consumers
{
    public class HeartsMessageConsumer : IConsumer<HeartsMessage>
    {
        public async Task Consume(ConsumeContext<HeartsMessage> context)
        {
            var userId = context.Message.UserId;
            // Place your logic here (e.g., update a database, increment a counter)

            //create materialized view

            Console.WriteLine($"[StatisticsService] Received Heart Message for User: {userId}");
        }
    }
}