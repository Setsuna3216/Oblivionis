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

// Review state of one card for the signed-in user. D = due date "yyyy-MM-dd".
public class ProgressDto
{
    public string D { get; set; } = "";
    public int X { get; set; }
}

public class DeckInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}

public class DeckResponse
{
    public DeckInfo Deck { get; set; } = new();
    public List<CardDto> Cards { get; set; } = new();
    public Dictionary<int, ProgressDto> Progress { get; set; } = new();
}
