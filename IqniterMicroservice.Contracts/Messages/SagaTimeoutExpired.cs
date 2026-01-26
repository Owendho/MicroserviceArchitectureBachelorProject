using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Messages
{
    public class SagaTimeoutExpired
    {
        public Guid CorrelationId { get; set; }
    }
}
