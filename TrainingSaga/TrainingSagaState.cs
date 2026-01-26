using MassTransit;

namespace TrainingSaga
{
    public class TrainingSagaState : SagaStateMachineInstance
    {
        public Guid CorrelationId { get; set; } // Links all messages together // The unique ID for this specific flow
        public string CurrentState { get; set; } // e.g., "Started" or "Completed"

        // Concurrency property (mapped automatically by MT)
        public byte[] RowVersion { get; set; }

        //public DateTime? StartTime { get; set; }
        public Guid UserId { get; set; }
        public int TotalHearts { get; set; }

        // Optional: Track completion of individual steps
        public bool StatisticsUpdated { get; set; }
        public bool UserHealthUpdated { get; set; }

        // Temporary storage for Health Data (to be sent to TrainingLog later)
        public int Weight { get; set; }
        public int Height { get; set; }
        public int HeartRateMax { get; set; }

        public Guid? ExpirationId { get; set; }


    }
}
