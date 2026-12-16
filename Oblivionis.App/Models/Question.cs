namespace Oblivionis.App.Models;

public class Question
{
    public int Id { get; set; }
    public string Tag { get; set; } = "";
    public string Text { get; set; } = "";
    public List<string> Options { get; set; } = new();
    public int CorrectIndex { get; set; }
    public List<string> Explanations { get; set; } = new();
    public string KeyPoint { get; set; } = "";
}
