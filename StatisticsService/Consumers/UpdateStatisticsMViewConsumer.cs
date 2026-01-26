using IqniterMicroservice.Contracts.Commands;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using StatisticsService.DataModels;
using StatisticsService.Persistance;
using IqniterMicroservice.Contracts.Messages;

namespace StatisticsService.Consumers
{
    public class UpdateStatisticsMViewConsumer : IConsumer<UpdateStatisticsMViewCommand>
    {
        private readonly StatisticsDbContext _statisticsDbContext;


        public UpdateStatisticsMViewConsumer(StatisticsDbContext statisticsDbContext)
        {
            _statisticsDbContext = statisticsDbContext;
        }

        public async Task Consume(ConsumeContext<UpdateStatisticsMViewCommand> context)
        {
            var heartsLog = await _statisticsDbContext.HeartsLogs.FirstOrDefaultAsync(x => x.UserID == context.Message.UserId);

            if(heartsLog == null)
            {
                heartsLog = new HeartsLog {Id = Guid.NewGuid(), UserID = context.Message.UserId };
                _statisticsDbContext.HeartsLogs.Add(heartsLog);
            }

            heartsLog.HeartsCount += context.Message.Hearts;
            heartsLog.TimeElapsed = DateTime.UtcNow;

            await _statisticsDbContext.SaveChangesAsync();

            // 2.IMPORTANT: Notify the Saga that we are finished
            // We publish this event so the Saga can transition to 'Finalized'

            Console.WriteLine("message consumed");

            await context.Publish<StatisticsMViewUpdated>(new
            {
                context.Message.CorrelationId,
                context.Message.UserId
            });


        }

    }
}
