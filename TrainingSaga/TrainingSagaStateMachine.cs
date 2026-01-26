using IqniterMicroservice.Contracts.Commands;
using IqniterMicroservice.Contracts.Events;
using IqniterMicroservice.Contracts.Messages;
using IqniterMicroservice.Contracts.CompensatingCommands;
using MassTransit;

namespace TrainingSaga
{
    public class TrainingSagaStateMachine : MassTransitStateMachine<TrainingSagaState>
    {
        public Schedule<TrainingSagaState, SagaTimeoutExpired> Timeout { get; private set; }
        public State Submitted { get; private set; } = null!;
        public State Accepted { get; private set; } = null!;
        public State UpdatingStatistics { get; private set; } = null!;
        public State UpdatingUserHealthInfo { get; private set; } = null!;
        public State Faulted { get; private set; } = null!;

        public Event<AddedHeartsLog> AddedHeartsLog { get; private set; } = null!;
        public Event<StatisticsMViewUpdated> StatisticsMViewUpdated { get; private set; } = null!;
        public Event<UserHealthUpdated> UserhealthUpdated { get; private set; } = null!;
        public Event<TRLUserHealthInfoMViewUpdated> UserHealthMViewUpdated { get; private set; } = null!;

        //Fault Events
        public Event<Fault<StatisticsMViewUpdated>> StatisticsMViewUpdatedFaulted { get; private set; } = null!;
        public Event<Fault<UserHealthUpdated>> UserhealthUpdatedFaulted { get; private set; } = null!;


        public TrainingSagaStateMachine()
        {
            Schedule(() => Timeout, x => x.ExpirationId, x => x.Delay = TimeSpan.FromMinutes(5));

            // Tell the Saga how to find itself when the timeout message returns
            Event(() => Timeout.Received, x => x.CorrelateById(m => m.Message.CorrelationId));

            InstanceState(x => x.CurrentState);

            // Correlations - Both must be able to "SelectId" to create the Saga record
            Event(() => AddedHeartsLog, x => x
                .CorrelateById(m => m.Message.CorrelationId)
                .SelectId(m => m.Message.CorrelationId));

            Event(() => UserhealthUpdated, x => x
                .CorrelateById(m => m.Message.CorrelationId)
                .SelectId(m => m.Message.CorrelationId));

            Event(() => StatisticsMViewUpdated, x => x.CorrelateById(m => m.Message.CorrelationId));


            Initially(
                When(AddedHeartsLog)
                    .Then(context => {
                        context.Saga.UserId = context.Message.UserID;
                        context.Saga.TotalHearts = context.Message.HeartCount;
                        Console.WriteLine($"Saga {context.Saga.CorrelationId} created via AddedHeartsLog");
                    }).Schedule(Timeout, context => new SagaTimeoutExpired { CorrelationId = context.Saga.CorrelationId })
                    .Send(new Uri("queue:statistics-service"), context => new UpdateStatisticsMViewCommand
                    {
                        CorrelationId = context.Saga.CorrelationId,
                        UserId = context.Saga.UserId,
                        Hearts = context.Saga.TotalHearts
                    })
                    .TransitionTo(Accepted)
            );

            Initially(
                When(UserhealthUpdated)
                    .Then(context => {
                        context.Saga.UserHealthUpdated = true;
                        context.Saga.Weight = context.Message.Weight;
                        context.Saga.Height = context.Message.Height;
                        context.Saga.HeartRateMax = context.Message.HeartRateMax;
                        Console.WriteLine($"Saga {context.Saga.CorrelationId} created via UserhealthUpdated");
                    }).Schedule(Timeout, context => new SagaTimeoutExpired { CorrelationId = context.Saga.CorrelationId })
                    .TransitionTo(Accepted)
                    .ThenAsync(context => CheckIfReadyToNotifyTrainingLog(context))
            );

            DuringAny(
            When(Timeout.Received)
        .Then(context => Console.WriteLine($"Saga {context.Saga.CorrelationId} timed out!"))
        .Send(new Uri("queue:account-service"), context => new RevertUserAccountUpdate
        {
            CorrelationId = context.Saga.CorrelationId,
            UserId = context.Saga.UserId,
            Reason = "Saga execution timeout exceeded"
        })
        .TransitionTo(Faulted));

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
                    }).Unschedule(Timeout)
                    .Finalize(),

                When(UserHealthMViewUpdated).Then(context => Console.WriteLine("Saga Finalized: TrainingLog confirmed update.")).Unschedule(Timeout)
                .Finalize(), // This marks the Saga as complete and removes it from the DB

                When(StatisticsMViewUpdatedFaulted)
                    .Then(context => {
                        Console.WriteLine($"Statistics Update Failed for {context.Saga.CorrelationId}");
                    })
                    .Send(new Uri("queue:account-service"), context => new RevertUserAccountUpdate
                    {
                        CorrelationId = context.Saga.CorrelationId,
                        UserId = context.Saga.UserId,
                        Reason = "Statistics Update Failed"
                    })
                    .TransitionTo(Faulted),


                When(UserhealthUpdatedFaulted)
                    .Send(new Uri("queue:account-service"), context => new RevertUserAccountUpdate
                    {
                        CorrelationId = context.Saga.CorrelationId,
                        UserId = context.Saga.UserId,
                        Reason = "Health Info Sync Failed"
                    })
                    .TransitionTo(Faulted)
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
                    HeartRateMax = context.Saga.HeartRateMax..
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
