using Microsoft.EntityFrameworkCore;
using MassTransit.EntityFrameworkCoreIntegration;

namespace TrainingSaga
{
    public class TrainingSagaDbContext : DbContext
    {
        public TrainingSagaDbContext(DbContextOptions<TrainingSagaDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // This is the magic line. It tells EF Core to look for any class 
            // inheriting from SagaClassMap (like the TrainingStateMap we discussed)
            // and apply those configurations to the database schema.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(TrainingSagaDbContext).Assembly);
        }
    }
}
