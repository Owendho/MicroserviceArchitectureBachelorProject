using Microsoft.EntityFrameworkCore;
using StatisticsService.DataModels;

namespace StatisticsService.Persistance
{
    public class StatisticsDbContext : DbContext
    {
        public StatisticsDbContext(DbContextOptions<StatisticsDbContext> options) : base(options)
        {
        }

        /*
        protected StatisticsDbContext()
        {
        }
        */
        public DbSet<HeartsLog> HeartsLogs { get; set; }
        public DbSet<CompensatedSaga> CompensatedSagas { get; set; }


    }
}
