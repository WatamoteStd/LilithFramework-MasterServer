
using System.Security.Claims;
using Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class MatchController : ControllerBase
{
    
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public MatchController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _config = configuration;
    }

    [HttpPost("{matchId:guid}/verify")]
    public async Task<IActionResult> VerifyMatch(Guid matchId)
    {
        
        var key = _config["InternalApi:Key"];
        var reqKey = Request.Headers["X-Internal-Key"].ToString();

        if(reqKey is null || string.IsNullOrWhiteSpace(reqKey) || !string.Equals(key, reqKey)) return Unauthorized("Invalid internal key");

        var userIdClaims = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if(string.IsNullOrEmpty(userIdClaims) || !long.TryParse(userIdClaims, out var userId))
        {
            return Unauthorized("Unauthorized user");
        }

        var part = await _context.MatchParticipants.AsNoTracking().FirstOrDefaultAsync(
            p => p.MatchId == matchId && p.UserId == userId
        );

        if(part == null) return Unauthorized("This player does not exists in this match.");

        return Ok(new { nickname = part.Nickname });

    }

    [HttpGet("{matchId:guid}/roster")]
    [AllowAnonymous]
    public async Task<IActionResult> RosterMatch(Guid matchId)
    {
        
        var key = _config["InternalApi:Key"];
        var reqKey = Request.Headers["X-Internal-Key"].ToString();
        if(reqKey is null || string.IsNullOrWhiteSpace(reqKey) || !string.Equals(key, reqKey)) return Unauthorized("Invalid internal key");

        var roster = await _context.MatchParticipants
            .AsNoTracking()
            .Where(p => p.MatchId == matchId)
            .OrderBy(p => p.Slot)
            .Select(p => new { p.UserId, p.Slot, p.Team, p.Nickname })
            .ToListAsync();

        if(roster.Count == 0) return NotFound("Match is not created yet. Try again later.");

        return Ok(roster);

    }

}