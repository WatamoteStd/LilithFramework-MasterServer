using Entities;
using Entities.Matches;
using Microsoft.EntityFrameworkCore;


namespace Data;

public class AppDbContext : DbContext
{
    
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        
    }

    public DbSet<User> Users {get; set;}
    public DbSet<GameMatch> Matches {get; set;}
    public DbSet<MatchParticipant> MatchParticipants {get; set;}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MatchParticipant>(e =>
        {
            e.HasKey(p => new { p.MatchId, p.UserId }); 

            e.HasIndex(p => new { p.MatchId, p.Slot }).IsUnique();
            e.Property(p => p.Nickname).HasMaxLength(32);

            e.HasOne(p => p.Match)
                .WithMany(m => m.Participants)
                .HasForeignKey(p => p.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

        });

    }

}