
namespace Entities.Matches;

public class MatchParticipant
{
    
    public Guid MatchId {get; set;}
    public GameMatch Match {get; set;} = null!;
    public User User {get; set;} = null!;
    public long UserId {get; set;}
    public byte Slot {get; set;}
    public byte Team {get; set;}
    public string Nickname {get; set;} = string.Empty;
    

}