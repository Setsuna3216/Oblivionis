namespace Oblivionis.App.Models;

// One card in the body of POST /api/import. Multiple choice uses Q/O/A/Ex/Kp; flashcards use Front/Back/Note.
public class ImportCard
{
    public string Tag { get; set; } = "General";
    public string? Q { get; set; }
    public List<string>? O { get; set; }
    public List<int>? A { get; set; }
    public List<string>? Ex { get; set; }
    public string? Kp { get; set; }
    public string? Front { get; set; }
    public string? Back { get; set; }
    public string? Note { get; set; }
}

public record ImportResult(string Type, List<ImportCard> Cards);
