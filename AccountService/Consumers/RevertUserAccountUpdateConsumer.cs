using IqniterMicroservice.Contracts.CompensatingCommands;
using MassTransit;
using Microsoft.EntityFrameworkCore;

using AccountService.Persistance;
namespace AccountService.Consumers
{
    public class RevertUserAccountUpdateConsumer : IConsumer<RevertUserAccountUpdate>
    {
        private readonly AccountDbContext _accountDbContext;

        public RevertUserAccountUpdateConsumer(AccountDbContext accountDbContext)
        {
            _accountDbContext = accountDbContext;
        }
        public async Task Consume(ConsumeContext<RevertUserAccountUpdate> context)
        {
            //var account = await _accountDbContext.userHealthInfoModels.FirstOrDefaultAsync(y => y.UserId == context.Message.User.UserId);

            Console.WriteLine($"Compensating: Reverting account {context.Message.UserId} due to {context.Message.Reason}");
        }
    }
}
