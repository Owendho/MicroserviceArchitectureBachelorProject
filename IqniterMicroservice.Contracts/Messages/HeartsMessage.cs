namespace IqniterMicroservice.Contracts.Messages
{
    public class HeartsMessage : IHeartsMessage
    {
        public Guid UserId { get; init; }
    }
}
