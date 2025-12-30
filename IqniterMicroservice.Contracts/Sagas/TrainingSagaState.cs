using System;
using System.Collections.Generic;
using System.Text;
using MassTransit;


namespace IqniterMicroservice.Contracts.Sagas
{
    public class TrainingSagaState : SagaStateMachineInstance
    {
        public Guid CorrelationId { get; set; } // Links all messages together // The unique ID for this specific flow
        public string CurrentState { get; set; } // e.g., "Started" or "Completed"
        //public DateTime? StartTime { get; set; }
        public Guid UserId { get; set; }

    }
}
