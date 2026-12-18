using System.Net.Sockets;
using Microsoft.Extensions.Caching.Memory;
using SharedContract.MatchmakerLibs.MatchQueue;
using SharedContract.OrchestratorData;
using NATS.Client.Core;
using NATS.Net;
using Data;
using Microsoft.EntityFrameworkCore;
using Entities.Matches;

namespace Services.Matchmake;

public class MatchReadyNatsListener : BackgroundService
{
    
    private readonly INatsConnection _nats;
    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _natsAdress = "orchestrator.match.ready";

    public MatchReadyNatsListener(INatsConnection nats, IMemoryCache cache, IServiceScopeFactory factory)
    {
        _nats = nats;
        _cache = cache;
        _scopeFactory = factory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while(!stoppingToken.IsCancellationRequested)
        {
            
            try
            {

                await foreach (var msg in _nats.SubscribeAsync<MatchCreateInfo>(_natsAdress, cancellationToken: stoppingToken))
                {

                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var match = await db.Matches.FirstOrDefaultAsync(m => m.Id == msg.Data.MatchId);

                    for(int attempts = 0; match is null && attempts < 10; attempts++)
                    {
                        await Task.Delay(400);
                        match = await db.Matches.FirstOrDefaultAsync(m => m.Id == msg.Data.MatchId);
                    }
                    

                    if(match is null)
                    {
                        Console.WriteLine($"[NATS] match ready but not found: {msg.Data.MatchId}");
                        continue;
                    }

                    match.ServerIp = msg.Data.ServerIp;
                    match.ServerPort = (ushort)msg.Data.Port;
                    match.State = MatchState.Playing;
                    match.StartedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync();


                    Console.WriteLine($"[NATS] Received match ready for players: {string.Join(",", msg.Data.PlayerIds ?? Array.Empty<long>())}");
                    if (msg.Data.PlayerIds == null) continue;

                    for (int i = 0; i < msg.Data.PlayerIds.Length; i++)
                    {
                        var curP = msg.Data.PlayerIds[i];
                        QueuePlayerStatusResponse info = new QueuePlayerStatusResponse
                        {
                            Ip = msg.Data.ServerIp,
                            Port = msg.Data.Port,
                            Status = QueuePlayerStatus.Find,
                            MatchId = msg.Data.MatchId
                        };

                        _cache.Set($"match:{curP}", info, TimeSpan.FromSeconds(120));

                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {    
            
                try
                {
                    await Task.Delay(5000, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

        }

    }

}