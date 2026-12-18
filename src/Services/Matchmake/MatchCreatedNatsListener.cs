
using Data;
using Entities.Matches;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NATS.Client.Core;
using SharedContract.OrchestratorData;

namespace Services.Matchmake;

public class MatchCreatedNatsListener : BackgroundService
{
    
    private readonly INatsConnection _nats;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _natsAdress = "matchmaking.created";

    public MatchCreatedNatsListener(INatsConnection connection, IServiceScopeFactory scopeFactory)
    {
        _nats = connection; 
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        
        while(!stoppingToken.IsCancellationRequested)
        {
            
            try
            {
                
                await foreach(var msg in _nats.SubscribeAsync<MatchCreateInfo>(_natsAdress, cancellationToken: stoppingToken))
                {

                    if (msg.Data.MatchId == Guid.Empty || msg.Data.PlayerIds is null || msg.Data.PlayerIds.Length == 0)
                    {
                        Console.WriteLine("[NATS] matchmaking.created: invalid message");
                        continue;
                    }       
                    
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var exists = await db.Matches.AnyAsync(m => m.Id == msg.Data.MatchId);

                    Console.WriteLine($"[NATS] > matchmaking.created < : {msg.Data.MatchId}, players={string.Join(",", msg.Data.PlayerIds ?? Array.Empty<long>())}, exists={exists}");

                    if(exists) continue;

                    var users = await db.Users
                        .AsNoTracking()
                        .Where(u => msg.Data.PlayerIds.Contains(u.Id))
                        .ToDictionaryAsync(u => u.Id);

                    var match = new GameMatch
                    {
                        Id = msg.Data.MatchId,
                        Mode = msg.Data.GameMode,
                        State = MatchState.Created,
                        ServerIp = "",
                        ServerPort = 0,
                        CreatedAt = DateTime.UtcNow
                    };

                    for(int i = 0; i < msg.Data.PlayerIds!.Length; i++)
                    {
                        
                        var pid = msg.Data.PlayerIds[i];
                       
                        var nick = users.TryGetValue(pid, out var user)
                            ? (string.IsNullOrWhiteSpace(user.Nickname) ? user.Username : user.Nickname)
                            : "Player";

                        match.Participants.Add(new MatchParticipant
                        {
                            MatchId = match.Id,
                            UserId = pid,
                            Slot = (byte)i,
                            Team = (byte)(i % 2),
                            Nickname = nick
                        });

                    }

                    db.Matches.Add(match);
                    await db.SaveChangesAsync();

                    Console.WriteLine($"[Db] saved {match.Id}");

                }

            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NATS] matchmaking.created error: {ex.Message}");
                try { await Task.Delay(5000, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }

        }

    }

}