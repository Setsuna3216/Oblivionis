
namespace Oblivionis.App.Models;

public class Question
{
    public string Text { get; set; } = "";
    public List<string> Options { get; set; } = new();
    public int CorrectIndex { get; set; }
    public string Explanation { get; set; } = "";

    public int Id { get; set; }

}

