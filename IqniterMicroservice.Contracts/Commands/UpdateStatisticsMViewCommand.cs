using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Commands
{
    public class UpdateStatisticsMViewCommand
    {
        public Guid CorrelationId { get; init; }
        public Guid UserId { get; init; }
        public int Hearts { get; init; }
    }
}
