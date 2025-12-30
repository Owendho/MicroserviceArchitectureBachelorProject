using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Messages
{
    public interface IHeartsMessage
    {
        public Guid UserId { get; init; }
    }
}
