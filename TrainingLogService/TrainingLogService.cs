using IqniterMicroservice.Contracts.Events;
using MassTransit;
using TrainingLogService.DataModels;
using TrainingLogService.Persistance;

namespace TrainingLogService
{
    public class TrainingLogService
    {
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly TrainingLogDbContext _trainingLogDb;

        public TrainingLogService(IPublishEndpoint publishEndpoint,  TrainingLogDbContext trainingLogDb)
        {
            _publishEndpoint = publishEndpoint;
            _trainingLogDb = trainingLogDb;
        }

        public async Task AddHearts(Guid userId, int count)
        {
            var log = new HeartsLog { Id = Guid.NewGuid(),UserID = userId, HeartsCount  = count, TimeElapsed = DateTime.Now};
            _trainingLogDb.Add(log);
            await _trainingLogDb.SaveChangesAsync();


            await _publishEndpoint.Publish<AddedHeartsLog>(new
            {
                CorrelationId = Guid.NewGuid(), // Ensure this matches the interface property name exactly
                UserId = userId,
                HeartCount = count,
                Timestamp = DateTime.UtcNow
            });
        }
    }
}
