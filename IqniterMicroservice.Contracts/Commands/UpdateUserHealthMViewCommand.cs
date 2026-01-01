using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Commands
{
    public class UpdateUserHealthMViewCommand
    {
        public Guid CorrelationId { get; init; }
        public Guid UserID { get; set; }
        public int HeartRateMax { get; init; }
        public int Weight { get; init; }
        public int Height { get; init; }
    }
}
