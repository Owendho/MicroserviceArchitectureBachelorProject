using Microsoft.EntityFrameworkCore;
using AccountService.DataModels;

namespace AccountService.Persistance
{
    public class AccountDbContext : DbContext
    {
        public AccountDbContext(DbContextOptions<AccountDbContext> options) : base(options) { }
        public DbSet<UserHealthInfoModel> userHealthInfoModels { get; set; }
    }
}
