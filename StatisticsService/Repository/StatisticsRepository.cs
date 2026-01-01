using Microsoft.EntityFrameworkCore;
using StatisticsService.DataModels;
using StatisticsService.Persistance;

namespace StatisticsService.Repository
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly StatisticsDbContext _context;

        public async Task SubtractHeartsAsync(Guid userId, int hearts, Guid correlationId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            // 1. Idempotency Check
            var alreadyDone = await _context.CompensatedSagas.AnyAsync(s => s.CorrelationId == correlationId);
            if (alreadyDone) return;

            // 2. Business Logic
            // (Assuming HeartsLog or a UserStats table holds the current balance)
            var log = await _context.HeartsLogs.FirstOrDefaultAsync(x => x.UserID == userId);
            if (log != null)
            {
                log.HeartsCount -= hearts;
            }

            // 3. Save tracking record
            _context.CompensatedSagas.Add(new CompensatedSaga
            {
                CorrelationId = correlationId,
                CompensatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
