using Oblivionis.App.Models;
using Oblivionis.App.Services;

namespace Oblivionis.App;

public partial class DecksPage : ContentPage
{
    readonly ApiService api;

    public DecksPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;

        SizeChanged += (_, _) =>
        {
            var width = Math.Min(760, Width - 32);
            if (width <= 0) return;
            DeckList.WidthRequest = width;
            HeaderBody.WidthRequest = width;
            TitleBlock.WidthRequest = width;
        };
    }

    // Runs every time the page shows, so the counts refresh after studying or importing.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        StatusLabel.Text = $"Signed in as {api.Username}";
        await LoadDecksAsync();
    }

    async Task LoadDecksAsync()
    {
        HintLabel.Text = "Loading...";
        try
        {
            DeckList.ItemsSource = await api.GetDecksAsync();
            HintLabel.Text = "Pick a deck to review.";
        }
        catch (Exception ex)
        {
            HintLabel.Text = $"Can't reach server: {ex.Message}";
        }
    }

    async void OnDeckTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not DeckSummary deck) return;

        if (deck.Type != "mcq")
        {
            HintLabel.Text = "Flashcard decks aren't supported in the app yet. Use the web version for now.";
            return;
        }

        await Shell.Current.GoToAsync($"study?deck={Uri.EscapeDataString(deck.Id)}&newLeft={deck.NewLeft}");
    }

    async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not DeckSummary deck) return;

        bool confirm = await DisplayAlertAsync("Delete deck",
            $"Delete \"{deck.Name}\" and all its review progress? This can't be undone.", "Delete", "Cancel");
        if (!confirm) return;

        try
        {
            await api.DeleteDeckAsync(deck.Id);
            await LoadDecksAsync();
        }
        catch (Exception ex)
        {
            HintLabel.Text = $"Couldn't delete: {ex.Message}";
        }
    }

    async void OnImportClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("import");

    async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await api.LogoutAsync();
        await Shell.Current.GoToAsync("//login");
    }
}
