using System.Text.Json;

namespace Oblivionis.Api;

// Builds a Card entity from imported fields; lists are stored as JSON strings.
public static class CardFactory
{
    public static Card ToCard(string key, int order, string? tag, string? q, List<string>? o, List<int>? a,
                              List<string>? ex, string? kp, string? front, string? back, string? note) => new()
    {
        Key = key,
        Order = order,
        Tag = tag ?? "General",
        Question = q ?? "",
        OptionsJson = JsonSerializer.Serialize(o ?? new()),
        AnswerJson = JsonSerializer.Serialize(a ?? new()),
        ExplanationsJson = JsonSerializer.Serialize(ex ?? new()),
        KeyPoint = kp ?? "",
        Front = front ?? "",
        Back = back ?? "",
        Note = note ?? ""
    };
}
