namespace Oblivionis.App.Models;

// One deck on the user's home page, as returned by GET /api/decks.
public class DeckSummary
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public int Total { get; set; }
    public int NewLeft { get; set; }
    public int Due { get; set; }
    public int Wrong { get; set; }

    public string Kind => Type == "mcq" ? $"Multiple choice · {Total} cards" : $"Flashcards · {Total} cards (web only for now)";
    public string Stats => $"{Due} due   ·   {NewLeft} new today   ·   {Wrong} mistakes";
}
