namespace StatisticsService.DataModels
{
    public class HeartsLog
    {
        public Guid Id { get; set; } // EF Core finds this automatically
        public Guid UserID { get; set; }

        public int HeartsCount { get; set; }

        public DateTime TimeElapsed { get; set; }
    }
}

