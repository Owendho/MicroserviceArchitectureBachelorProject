using System;
using System.Collections.Generic;
using System.Text;
using MassTransit;
using IqniterMicroservice.Contracts.Messages;
using IqniterMicroservice.Contracts.Commands;


namespace IqniterMicroservice.Contracts.Sagas
{
    public class TrainingStateMachine : MassTransitStateMachine<TrainingSagaState>
    {
        public State Submitted { get; private set; } = null!;
        public State Accepted { get; private set; } = null!;

        public State UpdatingStatistics { get; private set; } = null!;
        public State Active { get; private set; } = null!;

        // Define the Events the Saga cares about
        public Event<HeartsMessage> HeartAdded { get; private set; } = null!;

        //public record OrderNotFound(Guid OrderId);

        //commands
        public record AddHeartsLog(Guid UserId); //Statistics service should update its materialized view

        public TrainingStateMachine()
        {
            // Tell the Saga how to link incoming messages to the right Saga instance
            InstanceState(x => x.CurrentState);

            Initially(When(HeartAdded).Then(context => context.Saga.UserId = context.Message.UserId).TransitionTo(Submitted));
        }

        // State definitions

    }
}
