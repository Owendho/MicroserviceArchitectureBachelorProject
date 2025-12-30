namespace StatisticsService.DTO
{
    public class Heart
    {
        public DateTime EarnedAt { get; set; }
        public string UserId { get; set; } //Get from Account service. owns userId
    }
}
