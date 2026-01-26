namespace StatisticsService.Repository
{
    public interface IStatisticsRepository
    {
        Task SubtractHeartsAsync(Guid userId, int hearts, Guid correlationId);
    }
}
