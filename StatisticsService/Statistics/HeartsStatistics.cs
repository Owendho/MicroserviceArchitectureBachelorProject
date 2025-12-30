using StatisticsService.DTO;

namespace StatisticsService.Statistics
{
    public class HeartsStatistics
    {
        private readonly List<Heart> _hearts;

        public HeartsStatistics()
        {
            _hearts = new List<Heart>();
        }

        // Add a heart for a user
        public void AddHeart(string userId, DateTime earnedAt)
        {
            _hearts.Add(new Heart
            {
                UserId = userId,
                EarnedAt = earnedAt
            });
        }

        // Calculate average hearts per week for a specific user
        public double CalculateAverageHeartsPerWeek(string userId)
        {
            var userHearts = _hearts.Where(h => h.UserId == userId).ToList();

            if (userHearts.Count == 0)
            {
                return 0;
            }

            var firstHeart = userHearts.Min(h => h.EarnedAt);
            var lastHeart = userHearts.Max(h => h.EarnedAt);

            var totalDays = (lastHeart - firstHeart).TotalDays;

            // If all hearts were earned on the same day, consider it as one week
            if (totalDays == 0)
            {
                return userHearts.Count;
            }

            var totalWeeks = totalDays / 7.0;
            return userHearts.Count / totalWeeks;
        }

        // Calculate average hearts per week within a date range
        public double CalculateAverageHeartsPerWeek(string userId, DateTime startDate, DateTime endDate)
        {
            var userHearts = _hearts
                .Where(h => h.UserId == userId && h.EarnedAt >= startDate && h.EarnedAt <= endDate)
                .ToList();

            if (userHearts.Count == 0)
            {
                return 0;
            }

            var totalDays = (endDate - startDate).TotalDays;
            var totalWeeks = totalDays / 7.0;

            // Ensure at least one week for calculation
            if (totalWeeks < 1)
            {
                totalWeeks = 1;
            }

            return userHearts.Count / totalWeeks;
        }

        // Get total hearts for a user
        public int GetTotalHearts(string userId)
        {
            return _hearts.Count(h => h.UserId == userId);
        }

        // Get hearts earned in a specific week
        public int GetHeartsInWeek(string userId, DateTime weekStart)
        {
            var weekEnd = weekStart.AddDays(7);
            return _hearts.Count(h => h.UserId == userId && h.EarnedAt >= weekStart && h.EarnedAt < weekEnd);
        }

        // Get all hearts for a user (for testing/debugging)
        public IEnumerable<Heart> GetUserHearts(string userId)
        {
            return _hearts.Where(h => h.UserId == userId).OrderBy(h => h.EarnedAt);
        }

        //Get hearts from materialized view
    }
}

