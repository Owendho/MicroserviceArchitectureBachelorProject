using MassTransit;
using MassTransit.Transports;
using IqniterMicroservice.Contracts.Messages;

namespace StatisticsService
{
    public class TrainningLogConsumer : IConsumer<HeartsMessage>
    {
        //private readonly MyDbContext _dbContext;

        /*public TrainningLogConsumer(MyDbContext dbContext)
        {
            _dbContext = dbContext;
        }*/

        public async Task Consume(ConsumeContext<HeartsMessage> context)
        {
            var message = context.Message;
            Console.WriteLine(message);

            // Use your database directly
            //_dbContext.Orders.Add(new Order { Id = message.OrderId });
            //await _dbContext.SaveChangesAsync();


            // No need to manually "Ack" - if the method finishes, it's Acked.
            // If it throws an exception, it's Nacked and retried.
        }

    }
}
