using IqniterMicroservice.Contracts.Commands;
using IqniterMicroservice.Contracts.CompensatingCommands;
using IqniterMicroservice.Contracts.Messages;
using MassTransit;
using StatisticsService.Persistance;
using StatisticsService.Repository;

namespace StatisticsService.Consumers
{
    public class CompensatingStatisticsMViewConsumer : IConsumer<CompensatingStatisticsCommand>
    {
        //private readonly StatisticsDbContext _statisticsDbContext;
        private readonly IStatisticsRepository _statisticsRepository;

        public CompensatingStatisticsMViewConsumer(IStatisticsRepository statisticsRepository)
        {
            _statisticsRepository = statisticsRepository;
        }

        public async Task Consume(ConsumeContext<CompensatingStatisticsCommand> context)
        {
            var message = context.Message;

            await _statisticsRepository.SubtractHeartsAsync(context.Message.CorrelationId, context.Message.HeartsToSubstract, context.Message.UserID);

            await context.Publish(new CompensatedStatisticsMView
            {
                CorrelationId = context.Message.CorrelationId,
            });


        }
    }
}
