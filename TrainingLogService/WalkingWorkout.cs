namespace TrainingLogService
{
    public class WalkingWorkout
    {
        public DateOnly Date { get; set; }

        public int distanceKM { get; set; }

        public int AmountOfSteps { get; set; }

        public string? Summary { get; set; }
    }
}
