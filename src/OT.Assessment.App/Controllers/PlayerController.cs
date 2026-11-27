
using Microsoft.AspNetCore.Mvc;
using OT.Assessment.App.DTOs;
using OT.Assessment.App.Messaging;

namespace OT.Assessment.App.Controllers;

[ApiController]
[Route("api/player")]
public class PlayerController : ControllerBase
{
    private readonly IWagerPublisher _publisher;
    private readonly ILogger<PlayerController> _logger;

    public PlayerController(
        IWagerPublisher publisher,
        ILogger<PlayerController> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    [HttpPost("casinowager")]
    public IActionResult CreateWager(
        [FromBody] CasinoWagerRequest request)
    {
        try
        {
            _publisher.Publish(request);

            return Accepted(new
            {
                message = "Casino wager successfully queued.",
                wagerId = request.WagerId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish wager {WagerId}",
                request.WagerId);

            return StatusCode(503, new
            {
                message = "Unable to queue wager. Please retry.",
                wagerId = request.WagerId
            });
        }
    }


    [HttpGet("topSpenders")]
    public async Task<IActionResult> GetTopSpenders(
        [FromQuery] int count = 10,
        CancellationToken cancellationToken = default)
    {
        if (count < 1 || count > 100)
        {
            return BadRequest(
                "Count must be between 1 and 100.");
        }

        var result = await _db.CasinoWagers
            .AsNoTracking()
            .GroupBy(x => new
            {
                x.AccountId,
                x.Player.Username
            })
            .Select(g => new TopSpenderResponse(
                g.Key.AccountId,
                g.Key.Username,
                g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.TotalAmountSpend)
            .ThenBy(x => x.AccountId)
            .Take(count)
            .ToListAsync(cancellationToken);

        return Ok(result);
    }

}
