using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Events
{
    public record AddedHeartsLog
    {
        public Guid CorrelationId { get; init; } // The ID the Saga will track
        public Guid UserID { get; set; }
        public int HeartCount { get; init; }
        public DateTime Timestamp { get; init; }
    }
}
