namespace Oblivionis.App.Models;

public class CardDto
{
    public int Id { get; set; }
    public string Tag { get; set; } = "";
    public string Q { get; set; } = "";
    public List<string> O { get; set; } = new();
    public List<int> A { get; set; } = new();
    public List<string> Ex { get; set; } = new();
    public string Kp { get; set; } = "";
}

public class DeckResponse
{
    public List<CardDto> Cards { get; set; } = new();
}