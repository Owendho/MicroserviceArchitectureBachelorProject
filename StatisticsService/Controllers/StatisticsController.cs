using MassTransit;
using MassTransit.Transports;
using Microsoft.AspNetCore.Mvc;
using IqniterMicroservice.Contracts.Messages;

namespace StatisticsService.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class StatisticsController : ControllerBase
    {
        private readonly IPublishEndpoint _publishEndpoint;

        private static readonly string[] Summaries =
        [
            "stats1", "stats2", "stats3", "stats4", "stats5", "stat6"
        ];

        public StatisticsController(IPublishEndpoint publishEndpoint)
        {
            _publishEndpoint = publishEndpoint;
        }

        [HttpGet(Name = "GetWeatherForecast")]
        public IEnumerable<WalkingStatistics> Get()
        {
            return Enumerable.Range(1, 5).Select(index => new WalkingStatistics
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }

        /*public async Task GeHeartsLogData()//pass userid in parameter
        {
            // ... logic to get logs ...
            await _publishEndpoint.Publish(new HeartsMessage { UserId = 45345 });
            //return Ok();
        }*/
    }
}
