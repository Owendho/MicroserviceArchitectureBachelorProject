using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainingSaga
{
    public class TrainingSagaStateMap : SagaClassMap<TrainingSagaState>, IEntityTypeConfiguration<TrainingSagaState>
    {
        protected override void Configure(EntityTypeBuilder<TrainingSagaState> entity, ModelBuilder model)
        {
            entity.Property(x => x.CurrentState).HasMaxLength(64);

            // RowVersion for SQL Server concurrency
            entity.Property(x => x.RowVersion).IsRowVersion();

            // Ensure the CorrelationId is the Primary Key
            entity.HasKey(x => x.CorrelationId);
            entity.Property(x => x.CorrelationId).ValueGeneratedNever();
        }

        // This method satisfies the EF Core scanner
        public void Configure(EntityTypeBuilder<TrainingSagaState> entity)
        {
            Configure(entity, null!);
        }
    }
}
