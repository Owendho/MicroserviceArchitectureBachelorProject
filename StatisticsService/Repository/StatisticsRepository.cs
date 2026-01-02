using StatisticsService.DataModels;
using StatisticsService.Persistance;
using Microsoft.EntityFrameworkCore;

namespace StatisticsService.Repository
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly StatisticsDbContext _context;

        // ADD THIS CONSTRUCTOR
        public StatisticsRepository(StatisticsDbContext context)
        {
            _context = context;
        }

        public async Task SubtractHeartsAsync(Guid userId, int hearts, Guid correlationId)
        {
            // Now _context won't be null!
            using var transaction = await _context.Database.BeginTransactionAsync();

            // 1. Idempotency Check
            var alreadyDone = await _context.CompensatedSagas.AnyAsync(s => s.CorrelationId == correlationId);
            if (alreadyDone) return;

            // 2. Business Logic
            var log = await _context.HeartsLogs.FirstOrDefaultAsync(x => x.UserID == userId);
            if (log != null)
            {
                log.HeartsCount -= hearts;
            }

            // 3. Save tracking record
            _context.CompensatedSagas.Add(new CompensatedSaga
            {
                Id = Guid.NewGuid(), // Ensure you have an Id for the PK
                CorrelationId = correlationId,
                CompensatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}