using Microsoft.EntityFrameworkCore;

namespace Oblivionis.Api;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Salt { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int NewPerDay { get; set; } = 50;      // new cards per deck per day
    public DateTime? NewSince { get; set; }        // "reset today's count" moves the start of the day to this moment
}

public class Deck
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Group { get; set; } = "";
    public string Type { get; set; } = "mcq"; // "mcq" or "card"
    public int? OwnerId { get; set; }         // null = built-in deck everyone can use
    public List<Card> Cards { get; set; } = new();
}

public class Card
{
    public int Id { get; set; }
    public string DeckId { get; set; } = "";
    public string Key { get; set; } = "";
    public int Order { get; set; }
    public string Tag { get; set; } = "";

    public string Question { get; set; } = "";
    public string OptionsJson { get; set; } = "[]";
    public string AnswerJson { get; set; } = "[]";
    public string ExplanationsJson { get; set; } = "[]";
    public string KeyPoint { get; set; } = "";

    public string Front { get; set; } = "";
    public string Back { get; set; } = "";
    public string Note { get; set; } = "";
}

public class CardState
{
    public int UserId { get; set; }
    public int CardId { get; set; }
    public int Reps { get; set; }
    public int Interval { get; set; }
    public double Ease { get; set; } = 2.5;
    public int Lapses { get; set; }
    public int Correct { get; set; }
    public int Wrong { get; set; }
    public string Due { get; set; } = "";   // yyyy-MM-dd, local date
    public bool Mistake { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// Which decks a user can see beyond built-in/own ones (shared with them), and which are pinned to their home page.
public class DeckAccess
{
    public int UserId { get; set; }
    public string DeckId { get; set; } = "";
    public bool OnHome { get; set; }
}

public class ReviewLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CardId { get; set; }
    public int Grade { get; set; }
    public int IntervalAfter { get; set; }
    public DateTime ReviewedAt { get; set; }
}

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Deck> Decks => Set<Deck>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardState> CardStates => Set<CardState>();
    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();
    public DbSet<DeckAccess> DeckAccesses => Set<DeckAccess>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();

        b.Entity<Card>()
            .HasOne<Deck>().WithMany(d => d.Cards)
            .HasForeignKey(c => c.DeckId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<Card>().HasIndex(c => c.DeckId);

        b.Entity<CardState>().HasKey(s => new { s.UserId, s.CardId });
        b.Entity<CardState>()
            .HasOne<Card>().WithMany()
            .HasForeignKey(s => s.CardId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<CardState>()
            .HasOne<User>().WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<ReviewLog>()
            .HasOne<Card>().WithMany()
            .HasForeignKey(r => r.CardId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<ReviewLog>().HasIndex(r => new { r.UserId, r.ReviewedAt });

        b.Entity<DeckAccess>().HasKey(a => new { a.UserId, a.DeckId });
        b.Entity<DeckAccess>()
            .HasOne<Deck>().WithMany()
            .HasForeignKey(a => a.DeckId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<DeckAccess>()
            .HasOne<User>().WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
