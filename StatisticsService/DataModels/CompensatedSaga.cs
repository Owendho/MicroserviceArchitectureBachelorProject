using System.ComponentModel.DataAnnotations;

namespace StatisticsService.DataModels
{
    public class CompensatedSaga
    {
        public Guid Id { get; set; }
        public Guid CorrelationId { get; set; }
        public DateTime CompensatedAt { get; set; }
    }
}
