using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OtusWebAuction.BL.Bets.Dto;
using OtusWebAuction.BL.Bets.Request;
using OtusWebAuction.BL.Interfaces.Bet;
using OtusWebAuction.Domain.Enums;
using OtusWebAuction.Security;

namespace OtusWebAuction.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class BetController(IBetHandler betHandler, ILogger<BetController> logger) : ControllerBase
    {
        [Authorize]
        [HttpPost("CreateBet")]
        public async Task<IActionResult> CreateBet(CreateBetRequest request, CancellationToken ct)
        {
            if (User.GetUserId() is not { } customerId)
            {
                logger.LogWarning("CreateBet отклонён: в токене нет корректного sub");
                return Unauthorized();
            }

            BetResultDto result = await betHandler.CreateBet(request, customerId, ct);
            return result.Status switch
            {
                BetResultStatus.Created => StatusCode(StatusCodes.Status201Created, result.Response),
                _ => ToError(result)
            };
        }

        [Authorize]
        [HttpGet("GetBet/{id:long}")]
        public async Task<IActionResult> GetBet(long id, CancellationToken ct)
        {
            BetResultDto result = await betHandler.GetBet(id, ct);
            return result.Status switch
            {
                BetResultStatus.Found => Ok(result.Response),
                _ => ToError(result)
            };
        }

        [Authorize]
        [HttpGet("GetBetsByLot/{lotId:long}")]
        public async Task<IActionResult> GetBetsByLot(long lotId, CancellationToken ct)
        {
            BetResultDto result = await betHandler.GetBetsByLot(lotId, ct);
            return result.Status switch
            {
                BetResultStatus.Found => Ok(result.Items),
                _ => ToError(result)
            };
        }

        private ObjectResult ToError(BetResultDto result) => result.Status switch
        {
            BetResultStatus.NotFound => NotFound(result.Message),
            _ => BadRequest(result.Message)
        };
    }
}
