using Microsoft.EntityFrameworkCore;
using MassTransit.EntityFrameworkCoreIntegration;
using TrainingLogService.DataModels;


namespace TrainingLogService.Persistance
{
    public class TrainingLogDbContext : DbContext
    {
        public TrainingLogDbContext(DbContextOptions<TrainingLogDbContext> options) : base(options) { }
        public DbSet<HeartsLog> HeartsLogs { get; set; }
        public DbSet<UserHealthInfo> UserHealthInfo { get; set; }


    }
}
