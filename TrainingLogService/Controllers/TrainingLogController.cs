using IqniterMicroservice.Contracts.Messages;
using MassTransit;
using MassTransit.Transports;
using Microsoft.AspNetCore.Mvc;
using TrainingLogService.Persistance;
using TrainingLogService.DTOs;

namespace TrainingLogService.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class TrainingLogController : ControllerBase
    {
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly TrainingLogDbContext _trainingLogDb;
        private readonly TrainingLogService _trainingLogService;

        public TrainingLogController(IPublishEndpoint publishEndpoint, TrainingLogService trainingLogService)
        {
            _publishEndpoint = publishEndpoint;
            _trainingLogService = trainingLogService; // Correct: Assign parameter to the private field
        }

        private static readonly string[] Summaries =
        [
            "10 steps","50 steps", "100 steps", "150 steps", "200 steps", "250 steps", "300 steps", "350 steps", "400 steps", "450 steps", "500 steps"
        ];

        [HttpGet]
        public IEnumerable<WalkingWorkout> Get()
        {
            Random rnd = new Random();

            return Enumerable.Range(1, 5).Select(index => new WalkingWorkout
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                distanceKM = rnd.Next(1, 20),
                AmountOfSteps = rnd.Next(10, 500),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }

        // This will be at: GET /traininglog/AddHeart
        [HttpGet("AddHeart")]
        public async Task<IActionResult> AddHeart()
        {
            // Publish the message to RabbitMQ
            await _publishEndpoint.Publish(new HeartsMessage { UserId = Guid.NewGuid() }); //cast to guid //move this to persistance layer
            //need to add payload UserId, HeartCount, Timestamp, CorrelationId

            //add persistance logic

            return Ok("Message published to RabbitMQ!");
        }

        [HttpPost("AddHeartLog")]
        public async Task<IActionResult> AddHeartLog([FromBody] HeartLogRequest request)
        {
            // 1. Validate the input
            if (request.HeartsCount <= 0)
            {
                return BadRequest("Heart count must be greater than zero.");
            }

            // 2. Dependency Injection (Ideally, don't 'new' up your service)
            // Assuming _trainingLogService is injected via the constructor
            //await _trainingLogService.AddHearts(request.UserId, request.HeartsCount);

            await _trainingLogService.AddHearts(new Guid(), request.HeartsCount);

            return Ok(new { message = "Message published to RabbitMQ!", timestamp = DateTime.UtcNow });
        }

    }
}
