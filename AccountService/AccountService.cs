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

        public  AccountService(IPublishEndpoint publishEndpoint, AccountDbContext accountDb)
        {
            _publishEndpoint = publishEndpoint;
            _accountDb = accountDb;
        }

        public async Task UpdateUserHealthInfo(Guid userId, int weight, int height, int heartratemax)
        {
            var userInfo = new UserHealthInfoModel { UserID = userId, Weight = weight, Height = height, HeartRateMax = heartratemax};
            _accountDb.Add(userInfo);
            await _accountDb.SaveChangesAsync();

            await _publishEndpoint.Publish<UserHealthUpdated>(new
            {
                CorrelationId = Guid.NewGuid(),
                UserID = userId,
                Weight = weight,
                Height = height,
                Heartratemax = heartratemax
            });
        }
    }
}
