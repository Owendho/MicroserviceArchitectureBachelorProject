using Microsoft.AspNetCore.Mvc;
using AccountService.DTOs;
using MassTransit;
using AccountService.Persistance;

namespace AccountService.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly AccountService _accountService;
        private readonly AccountDbContext _accountDbContext;
        public AccountController(IPublishEndpoint publishEndpoint, AccountService accountService, AccountDbContext accountDbContext) {
            _publishEndpoint = publishEndpoint;
            _accountDbContext = accountDbContext;
            _accountService = accountService;
        }

        [HttpPost("UpdateUserInfo")]
        [Microsoft.AspNetCore.Http.Timeouts.RequestTimeout("Strict5Sec")]
        public async Task<IActionResult> UpdateHealthInfo([FromBody] UserHealthInfo userHealthInfo)
        {
            try
            {
                if (userHealthInfo == null)
                {
                    return BadRequest("Input User info.");
                }

                //Add logic
                await _accountService.UpdateUserHealthInfo(userHealthInfo.UserId, userHealthInfo.Weight, userHealthInfo.Height, userHealthInfo.HeartRateMax);

                return Ok(new { message = "Message published to RabbitMQ!", timestamp = DateTime.UtcNow });
            }
            catch (OperationCanceledException)
            {
                return StatusCode(503, "Service busy or dependency timeout.");
            }

        }
    }
}
