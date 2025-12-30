using System;
using System.Collections.Generic;
using System.Text;

namespace IqniterMicroservice.Contracts.Commands
{
    public record AddHeartsLog(Guid UserId); //tells statistics service to add hearts

}
