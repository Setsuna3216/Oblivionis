using System.Text;
using Oblivionis.App.Models;

namespace Oblivionis.App.Services;

// Turns a CSV (or tab-separated) file into cards, using the same columns as the web version:
//   Multiple choice: Question, OptionA..OptionF, Answer (letters, e.g. "B" or "ACD"), optional Tag, ExplainA..F, KeyPoint
//   Flashcards:      Front, Back, optional Tag, Note
public static class CsvImporter
{
    const string Letters = "ABCDEF";

    public static ImportResult Parse(string text)
    {
        var rows = ParseRows(text.TrimStart('\uFEFF'));
        if (rows.Count < 2) throw new FormatException("The file needs a header row and at least one card.");

        var header = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
        var records = rows.Skip(1).Select(r => ToRecord(header, r)).ToList();

        bool isMcq = header.Contains("question") || header.Contains("q");
        var cards = isMcq ? records.Select(ToQuestion).ToList() : records.Select(ToFlashcard).ToList();

        cards = cards.Where(c => isMcq ? c.O!.Count >= 2 && c.A!.Count > 0 : !string.IsNullOrEmpty(c.Front)).ToList();
        if (cards.Count == 0) throw new FormatException("No valid cards found. Check the column names.");

        return new ImportResult(isMcq ? "mcq" : "card", cards);
    }

    static Dictionary<string, string> ToRecord(List<string> header, List<string> row)
    {
        var record = new Dictionary<string, string>();
        for (int i = 0; i < header.Count; i++)
            record[header[i]] = i < row.Count ? row[i].Trim() : "";
        return record;
    }

    static string Get(Dictionary<string, string> r, params string[] keys)
    {
        foreach (var k in keys)
            if (r.TryGetValue(k, out var v) && v != "") return v;
        return "";
    }

    static ImportCard ToQuestion(Dictionary<string, string> r)
    {
        var options = new List<string>();
        var explanations = new List<string>();
        foreach (var letter in Letters.ToLowerInvariant())
        {
            var option = Get(r, "option" + letter, letter.ToString());
            if (option == "") continue;
            options.Add(option);
            explanations.Add(Get(r, "explain" + letter, "ex" + letter));
        }

        var answer = Get(r, "answer").ToUpperInvariant()
            .Where(Letters.Contains)
            .Select(ch => ch - 'A')
            .Where(i => i < options.Count)
            .Distinct()
            .ToList();

        return new ImportCard
        {
            Tag = Fallback(Get(r, "tag", "topic"), "General"),
            Q = Get(r, "question", "q"),
            O = options,
            A = answer,
            Ex = explanations,
            Kp = Get(r, "keypoint", "explanation")
        };
    }

    static ImportCard ToFlashcard(Dictionary<string, string> r) => new()
    {
        Tag = Fallback(Get(r, "tag", "topic"), "General"),
        Front = Get(r, "front", "term"),
        Back = Get(r, "back", "definition"),
        Note = Get(r, "note", "tip")
    };

    static string Fallback(string value, string fallback) => value == "" ? fallback : value;

    // RFC 4180: quoted fields may contain commas, quotes ("") and line breaks. Commas or tabs separate fields.
    static List<List<string>> ParseRows(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;

        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = false;
                }
                else field.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',' || ch == '\t') { row.Add(field.ToString()); field.Clear(); }
            else if (ch == '\n') { row.Add(field.ToString()); field.Clear(); rows.Add(row); row = new(); }
            else if (ch != '\r') field.Append(ch);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }

        return rows.Where(r => r.Any(f => f.Trim() != "")).ToList();
    }
}
