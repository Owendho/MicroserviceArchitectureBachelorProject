using IqniterMicroservice.Contracts.Commands;
using IqniterMicroservice.Contracts.Events;
using IqniterMicroservice.Contracts.Messages;
using MassTransit;

namespace TrainingSaga
{
    public class TrainingSagaStateMachine : MassTransitStateMachine<TrainingSagaState>
    {
        public State Submitted { get; private set; } = null!;
        public State Accepted { get; private set; } = null!;
        public State UpdatingStatistics { get; private set; } = null!;

        public Event<AddedHeartsLog> AddedHeartsLog { get; private set; } = null!;
        public Event<StatisticsMViewUpdated> StatisticsMViewUpdated { get; private set; } = null!;

        public TrainingSagaStateMachine()
        {
            InstanceState(x => x.CurrentState);

            // This tells the saga to use the ID from the message
            Event(() => AddedHeartsLog, x => x.CorrelateById(m => m.Message.CorrelationId));
            Event(() => StatisticsMViewUpdated, x => x.CorrelateById(m => m.Message.CorrelationId));

            Initially(When(AddedHeartsLog).Then(context =>
            {
                context.Saga.UserId = context.Message.UserID;
                context.Saga.TotalHearts = context.Message.HeartCount;
            }).TransitionTo(UpdatingStatistics).Send(new Uri("queue:statistics-service"), context => new UpdateStatisticsMViewCommand
            {
                CorrelationId = context.Saga.CorrelationId,
                UserId = context.Saga.UserId,
                Hearts = context.Saga.TotalHearts,
            }));

            During(UpdatingStatistics, When(StatisticsMViewUpdated).Finalize());

            // Optional: Remove the record from the DB once finalized to save space
            SetCompletedWhenFinalized();
        }
    }
}
