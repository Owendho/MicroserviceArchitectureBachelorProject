using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.CompensatingCommands
{
    public class CompensatingStatisticsCommand
    {
        public Guid CorrelationId { get; set; }
        public Guid UserID { get; set; }
        public int HeartsToSubstract { get; set; }

    }
}
