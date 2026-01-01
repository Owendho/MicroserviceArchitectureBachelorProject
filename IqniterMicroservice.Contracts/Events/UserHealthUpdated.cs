using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Events
{
    public record UserHealthUpdated
    {
        public Guid CorrelationId { get; init; } // The ID the Saga will track
        public Guid UserID { get; set; }
        //public string UserName { get; init; }
        public int HeartRateMax {  get; init; }
        public int Weight {  get; init; }
        public int Height {  get; init; }

    }
}
