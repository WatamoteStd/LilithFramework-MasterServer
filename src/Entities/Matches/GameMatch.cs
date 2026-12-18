
using SharedContract.MatchmakerLibs;

namespace Entities.Matches;

public class GameMatch
{
    
    public Guid Id {get; set;} = Guid.NewGuid();
    public MatchProperty Mode {get; set;}
    public MatchState State {get; set;} = MatchState.Created;
    public string ServerIp {get; set;} = string.Empty;
    public ushort ServerPort {get; set;} = 0;
    public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
    public DateTime? StartedAt {get; set;}
    public DateTime? FinishedAt {get; set;}
    public List<MatchParticipant> Participants {get; set;} = new();

}