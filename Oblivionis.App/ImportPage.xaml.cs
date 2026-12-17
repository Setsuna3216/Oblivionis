using Oblivionis.App.Models;
using Oblivionis.App.Services;

namespace Oblivionis.App;

public partial class ImportPage : ContentPage
{
    static readonly FilePickerFileType CsvFiles = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.WinUI, new[] { ".csv", ".tsv", ".txt" } },
        { DevicePlatform.MacCatalyst, new[] { "public.comma-separated-values-text", "public.plain-text" } },
        { DevicePlatform.iOS, new[] { "public.comma-separated-values-text", "public.plain-text" } },
        { DevicePlatform.Android, new[] { "text/csv", "text/comma-separated-values", "text/plain", "text/tab-separated-values" } }
    });

    readonly ApiService api;
    ImportResult? parsed;

    public ImportPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;

        SizeChanged += (_, _) =>
        {
            var width = Math.Min(760, Width - 32);
            if (width <= 0) return;
            Body.WidthRequest = width;
            HeaderBody.WidthRequest = width;
        };
    }

    async void OnChooseClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choose a CSV file",
                FileTypes = CsvFiles
            });
            if (file is null) return; // user cancelled

            using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var text = await reader.ReadToEndAsync();

            parsed = CsvImporter.Parse(text);

            FileLabel.Text = file.FileName;
            PreviewLabel.Text = parsed.Type == "mcq"
                ? $"Found {parsed.Cards.Count} multiple-choice questions."
                : $"Found {parsed.Cards.Count} flashcards.";
            PreviewLabel.IsVisible = true;

            if (string.IsNullOrWhiteSpace(NameEntry.Text))
                NameEntry.Text = System.IO.Path.GetFileNameWithoutExtension(file.FileName);

            ImportButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            parsed = null;
            ImportButton.IsEnabled = false;
            PreviewLabel.IsVisible = false;
            ShowError($"Couldn't read that file: {ex.Message}");
        }
    }

    async void OnImportClicked(object? sender, EventArgs e)
    {
        if (parsed is null) return;

        var name = NameEntry.Text?.Trim() ?? "";
        if (name == "")
        {
            ShowError("Give the deck a name.");
            return;
        }

        ErrorLabel.IsVisible = false;
        ImportButton.IsEnabled = false;
        ImportButton.Text = "Importing…";
        try
        {
            await api.ImportAsync(name, parsed.Type, parsed.Cards);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            ShowError($"Import failed: {ex.Message}");
            ImportButton.IsEnabled = true;
        }
        finally
        {
            ImportButton.Text = "Import";
        }
    }

    async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
