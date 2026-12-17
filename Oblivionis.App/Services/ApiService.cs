using System.Net;
using System.Net.Http.Json;
using Oblivionis.App.Models;

namespace Oblivionis.App.Services;

public class ApiService
{
    HttpClient http = new();

    public string Username { get; private set; } = "";

    public void Connect(string baseUrl)
    {
        var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
        http = new HttpClient(handler)
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(30) // the free Azure tier can take a while to wake up
        };
    }

    public Task LoginAsync(string username, string password) => AuthAsync("/api/login", username, password);

    public Task RegisterAsync(string username, string password) => AuthAsync("/api/register", username, password);

    async Task AuthAsync(string path, string username, string password)
    {
        var res = await http.PostAsJsonAsync(path, new { username, password });
        await EnsureOkAsync(res);
        Username = username;
    }

    public async Task LogoutAsync()
    {
        try { await http.PostAsync("/api/logout", null); } catch { }
        Username = "";
    }

    public async Task<List<DeckSummary>> GetDecksAsync()
    {
        return await http.GetFromJsonAsync<List<DeckSummary>>("/api/decks") ?? new();
    }

    public async Task<DeckResponse> GetDeckAsync(string deckId)
    {
        return await http.GetFromJsonAsync<DeckResponse>($"/api/decks/{Uri.EscapeDataString(deckId)}") ?? new();
    }

    // Creates a new deck for the signed-in user; it shows up on their home page. Returns the number of cards.
    public async Task<int> ImportAsync(string name, string type, List<ImportCard> cards)
    {
        var res = await http.PostAsJsonAsync("/api/import", new { name, type, cards });
        await EnsureOkAsync(res);
        var body = await res.Content.ReadFromJsonAsync<ImportResponse>();
        return body?.Count ?? cards.Count;
    }

    // Only the owner can delete a deck; the server returns 404 for anyone else.
    public async Task DeleteDeckAsync(string deckId)
    {
        var res = await http.DeleteAsync($"/api/decks/{Uri.EscapeDataString(deckId)}");
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
            throw new Exception("You can only delete decks you imported.");
        await EnsureOkAsync(res);
    }

    public async Task ReviewAsync(int cardId, int grade)
    {
        var res = await http.PostAsJsonAsync("/api/review", new { cardId, grade });
        await EnsureOkAsync(res);
    }

    static async Task EnsureOkAsync(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return;

        var message = res.ReasonPhrase ?? res.StatusCode.ToString();
        try
        {
            var error = await res.Content.ReadFromJsonAsync<ApiError>();
            if (!string.IsNullOrEmpty(error?.Error)) message = error.Error;
        }
        catch { }

        throw new Exception(message);
    }
}

public record ApiError(string? Error);
public record ImportResponse(string Id, int Count);
