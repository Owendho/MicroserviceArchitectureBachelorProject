using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Messages
{
    public class StatisticsMViewUpdated
    {
        public Guid CorrelationId { get; init; }
        public Guid UserId { get; init; }
    }
}
