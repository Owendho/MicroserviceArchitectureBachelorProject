using MassTransit;
using IqniterMicroservice.Contracts.Commands;
using IqniterMicroservice.Contracts.Messages;
using TrainingLogService.Persistance;
using Microsoft.EntityFrameworkCore;
using TrainingLogService.DataModels;

namespace TrainingLogService.Consumers
{
    public class UpdatedUserHealthConsumer : IConsumer<UpdateUserHealthMViewCommand>
    {
        //Updates traininglog materialized view with userhealth info
        private readonly TrainingLogDbContext _trainingLogDbContext;

        public UpdatedUserHealthConsumer(TrainingLogDbContext trainingLogDbContext)
        {
            _trainingLogDbContext = trainingLogDbContext;
        }

        public async Task Consume(ConsumeContext<UpdateUserHealthMViewCommand> context)
        {
            var userHealthInfo = await _trainingLogDbContext.UserHealthInfo.FirstOrDefaultAsync(x => x.UserID == context.Message.UserID);

            if (userHealthInfo == null)
            {
                userHealthInfo = new UserHealthInfo { Id = Guid.NewGuid(),UserID = context.Message.UserID};
                _trainingLogDbContext.Add(userHealthInfo);
            }

            userHealthInfo.HeartRateMax = context.Message.HeartRateMax;
            userHealthInfo.Height = context.Message.Height;
            userHealthInfo.Weight = context.Message.Weight;

            await _trainingLogDbContext.SaveChangesAsync();

            Console.WriteLine("updatedUserHealthInfo message consumed");

            await context.Publish<TRLUserHealthInfoMViewUpdated>(new
            {
                context.Message.CorrelationId,
                context.Message.UserID
            });
        }
    }
}
