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
            Timeout = TimeSpan.FromSeconds(10)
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
