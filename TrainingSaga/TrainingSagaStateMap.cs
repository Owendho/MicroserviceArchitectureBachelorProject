using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrainingSaga;


public class TrainingSagaStateMap : SagaClassMap<TrainingSagaState>, IEntityTypeConfiguration<TrainingSagaState>
{
    protected override void Configure(EntityTypeBuilder<TrainingSagaState> entity, ModelBuilder model)
    {
        // ADD THIS LINE - Force EF to use the exact table name you created in SQL
        entity.ToTable("TrainingSagaState");

        entity.Property(x => x.CurrentState).HasMaxLength(64);

        entity.Property(x => x.RowVersion).IsRowVersion();

        entity.HasKey(x => x.CorrelationId);
        entity.Property(x => x.CorrelationId).ValueGeneratedNever();
    }

    public void Configure(EntityTypeBuilder<TrainingSagaState> entity)
    {
        Configure(entity, null!);
    }
}