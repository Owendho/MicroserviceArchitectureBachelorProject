using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.CompensatingCommands
{
    public class RevertUserAccountUpdate
    {
        public Guid CorrelationId { get; set; }
        public Guid UserId { get; set; }
        public string Reason { get; set; } 
    }
}
