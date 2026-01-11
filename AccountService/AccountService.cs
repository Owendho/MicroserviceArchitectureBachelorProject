using MassTransit;
using AccountService.Persistance;
using AccountService.DataModels;
using IqniterMicroservice.Contracts.Events;
namespace AccountService
{
    public class AccountService
    {
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly AccountDbContext _accountDb;
        private readonly ILogger<AccountService> _logger;
        public  AccountService(IPublishEndpoint publishEndpoint, AccountDbContext accountDb, ILogger<AccountService> logger)
        {
            _publishEndpoint = publishEndpoint;
            _accountDb = accountDb;
            _logger = logger;
        }

        public async Task UpdateUserHealthInfo(Guid userId, int weight, int height, int heartratemax)
        {
            var userInfo = new UserHealthInfoModel { Id = Guid.NewGuid(),UserID = userId, Weight = weight, Height = height, HeartRateMax = heartratemax};
            _accountDb.Add(userInfo);
            await _accountDb.SaveChangesAsync();

            Console.WriteLine("Attempting to publish message to RabbitMQ");
            await _publishEndpoint.Publish<UserHealthUpdated>(new
            {
                CorrelationId = Guid.NewGuid(), // Or a passed in CorrelationId if part of a larger flow
                UserID = userId,               // Matches Contract
                HeartRateMax = heartratemax,   // FIXED: Capital 'R' to match Contract
                Weight = weight,               // Matches Contract
                Height = height                // Matches Contract
            });
        }
    }
}
