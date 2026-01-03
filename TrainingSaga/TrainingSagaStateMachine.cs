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
        // 1. Add the correct completion event at the top
        public Event<TRLUserHealthInfoMViewUpdated> UserHealthMViewUpdated { get; private set; } = null!;

        //Fault Events
        public Event<Fault<StatisticsMViewUpdated>> StatisticsMViewUpdatedFaulted { get; private set; } = null!;
        public Event<Fault<UserHealthUpdated>> UserhealthUpdatedFaulted { get; private set; } = null!;

        //traininglog-service

        public TrainingSagaStateMachine()
        {
            InstanceState(x => x.CurrentState);

            // Correlations - Both must be able to "SelectId" to create the Saga record
            Event(() => AddedHeartsLog, x => x
                .CorrelateById(m => m.Message.CorrelationId)
                .SelectId(m => m.Message.CorrelationId));

            Event(() => UserhealthUpdated, x => x
                .CorrelateById(m => m.Message.CorrelationId)
                .SelectId(m => m.Message.CorrelationId));

            Event(() => StatisticsMViewUpdated, x => x.CorrelateById(m => m.Message.CorrelationId));

            // 1. First possible starter: Hearts Log
            Initially(
                When(AddedHeartsLog)
                    .Then(context => {
                        context.Saga.UserId = context.Message.UserID;
                        context.Saga.TotalHearts = context.Message.HeartCount;
                        Console.WriteLine($"Saga {context.Saga.CorrelationId} created via AddedHeartsLog");
                    })
                    .Send(new Uri("queue:statistics-service"), context => new UpdateStatisticsMViewCommand
                    {
                        CorrelationId = context.Saga.CorrelationId,
                        UserId = context.Saga.UserId,
                        Hearts = context.Saga.TotalHearts
                    })
                    .TransitionTo(Accepted)
            );

            // 2. Second possible starter: Health Update
            Initially(
                When(UserhealthUpdated)
                    .Then(context => {
                        context.Saga.UserHealthUpdated = true;
                        context.Saga.Weight = context.Message.Weight;
                        context.Saga.Height = context.Message.Height;
                        context.Saga.HeartRateMax = context.Message.HeartRateMax;
                        Console.WriteLine($"Saga {context.Saga.CorrelationId} created via UserhealthUpdated");
                    })
                    .TransitionTo(Accepted)
                    .ThenAsync(context => CheckIfReadyToNotifyTrainingLog(context))
            );

            // 3. Handle subsequent events once the Saga is already "Accepted"
            During(Accepted,
                When(AddedHeartsLog)
                    .Then(context =>
                    {
                        context.Saga.TotalHearts = context.Message.HeartCount;
                    })
                    .Send(new Uri("queue:statistics-service"), context => new UpdateStatisticsMViewCommand
                    {
                        CorrelationId = context.Saga.CorrelationId,
                        UserId = context.Saga.UserId,
                        Hearts = context.Saga.TotalHearts
                    }),

                When(UserhealthUpdated)
                    .Then(context =>
                    {
                        context.Saga.UserHealthUpdated = true;
                        context.Saga.Weight = context.Message.Weight;
                        context.Saga.Height = context.Message.Height;
                        context.Saga.HeartRateMax = context.Message.HeartRateMax;
                    })
                    .ThenAsync(context => CheckIfReadyToNotifyTrainingLog(context!)),
                /*
                When(StatisticsMViewUpdated)
                    .Then(context => {
                        context.Saga.StatisticsUpdated = true;
                        Console.WriteLine("Statistics flow finished.");
                    })
                    .ThenAsync(context => CheckIfReadyToNotifyTrainingLog(context!))*/

                When(StatisticsMViewUpdated)
                    .Then(context =>
                    {
                        context.Saga.StatisticsUpdated = true;
                        Console.WriteLine("Statistics flow finished.");
                    })
                    .Finalize(),
                When(UserHealthMViewUpdated).Then(context => Console.WriteLine("Saga Finalized: TrainingLog confirmed update."))
                .Finalize() // This marks the Saga as complete and removes it from the DB

            );
        }

        // Logic to check if both separate flows are finished
        private async Task CheckIfReadyToNotifyTrainingLog(BehaviorContext<TrainingSagaState> context)
        {
            if (context.Saga.UserHealthUpdated)
            {
                await context.Send(new Uri("queue:updated-user-health"), new UpdateUserHealthMViewCommand
                {
                    CorrelationId = context.Saga.CorrelationId,
                    Weight = context.Saga.Weight,
                    Height = context.Saga.Height,
                    HeartRateMax = context.Saga.HeartRateMax
                    // ...
                });
                Console.WriteLine("UserHealthUpdate flow complete! TrainingLog notified.");
            }
        }

        private async Task CheckIfReadyToNotifyStatistics(BehaviorContext<TrainingSagaState> context)
        {
            if (context.Saga.UserHealthUpdated)
            {
                await context.Send(new Uri("queue:updated-user-health"), new UpdateUserHealthMViewCommand
                {
                    CorrelationId = context.Saga.CorrelationId,
                    Weight = context.Saga.Weight,
                    Height = context.Saga.Height,
                    HeartRateMax = context.Saga.HeartRateMax
                    // ...
                });
                Console.WriteLine("AddedHeartlog flow complete! TrainingLog notified.");
            }
        }
    }
}
