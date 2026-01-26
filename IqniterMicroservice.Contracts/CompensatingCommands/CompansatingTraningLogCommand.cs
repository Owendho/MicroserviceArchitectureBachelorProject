using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.CompensatingCommands
{
    public class CompansatingTraningLogCommand
    {
        public Guid CorrelationId { get; set; }
        public Guid UserID { get; set; }
    }
}
