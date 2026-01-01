using IqniterMicroservice.Contracts.Commands;
using IqniterMicroservice.Contracts.Events;
using IqniterMicroservice.Contracts.Messages;
using IqniterMicroservice.Contracts.CompensatingCommands;
using MassTransit;

namespace TrainingSaga
{
    public class TrainingSagaStateMachine : MassTransitStateMachine<TrainingSagaState>
    {
        public State Submitted { get; private set; } = null!;
        public State Accepted { get; private set; } = null!;
        public State UpdatingStatistics { get; private set; } = null!;
        public State UpdatingUserHealthInfo { get; private set; } = null!;
        public State Faulted { get; private set; } = null!;

        public Event<AddedHeartsLog> AddedHeartsLog { get; private set; } = null!;
        public Event<StatisticsMViewUpdated> StatisticsMViewUpdated { get; private set; } = null!;
        public Event<UserHealthUpdated> UserhealthUpdated { get; private set; } = null!;

        //Fault Events
        public Event<Fault<StatisticsMViewUpdated>> StatisticsMViewUpdatedFaulted { get; private set; } = null!;
        public Event<Fault<UserHealthUpdated>> UserhealthUpdatedFaulted { get; private set; } = null!;

        //traininglog-service

        public TrainingSagaStateMachine()
        {
            InstanceState(x => x.CurrentState);

            // This tells the saga to use the ID from the message
            Event(() => AddedHeartsLog, x => x.CorrelateById(m => m.Message.CorrelationId));
            Event(() => StatisticsMViewUpdated, x => x.CorrelateById(m => m.Message.CorrelationId));
            Event(() => UserhealthUpdated, x => x.CorrelateById(m => m.Message.CorrelationId));

            //Fault events
            Event(() => StatisticsMViewUpdatedFaulted, x => x.CorrelateById(m => m.Message.Message.CorrelationId));
            Event(() => UserhealthUpdatedFaulted, x => x.CorrelateById(m => m.Message.Message.CorrelationId));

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

            DuringAny(When(UserhealthUpdated).Send(new Uri("queue:traininglog-service"), context => new UpdateUserHealthMViewCommand
            {
                CorrelationId = context.Message.CorrelationId,
                UserID = context.Message.UserID,
                HeartRateMax = context.Message.HeartRateMax,
                Height = context.Message.Height,
                Weight = context.Message.Weight
            }).TransitionTo(UpdatingUserHealthInfo));


            // --- Handling Completions ---
            During(UpdatingStatistics, When(StatisticsMViewUpdated));

            During(UpdatingUserHealthInfo, When(UserhealthUpdated).Finalize());

            // Optional: Remove the record from the DB once finalized to save space
            SetCompletedWhenFinalized();

            During(UpdatingStatistics, When(StatisticsMViewUpdatedFaulted).Then(context => Console.WriteLine($"Updating statstics for {context.Saga.CorrelationId}"))
                .Send(new Uri("queue:statistics-service"), context => new CompensatingStatisticsCommand
                {
                    CorrelationId = context.Saga.CorrelationId,
                    UserID = context.Saga.UserId,
                    HeartsToSubstract = context.Saga.TotalHearts,
                }).TransitionTo(Faulted));

        }
    }
}
