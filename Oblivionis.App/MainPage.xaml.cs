using System.Diagnostics;
using Oblivionis.App.Models;
using Oblivionis.App.Services;

namespace Oblivionis.App;

// Study page. Opened with: study?deck=<deckId>&newLeft=<n>
public partial class MainPage : ContentPage, IQueryAttributable
{
    const int MaxRepeats = 3;

    readonly ApiService api;
    List<Question> questions = new();
    Dictionary<int, int> againCount = new();
    string deckId = "";
    int newLeft = 0;

    int index = 0;
    Question question = new();
    bool answered = false;
    List<Border> options = new();
    List<Label> whyLabels = new();

    public MainPage(ApiService api)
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

    // Shell calls this with the values from the navigation URL.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        deckId = Convert.ToString(query["deck"]) ?? "";
        newLeft = int.TryParse(Convert.ToString(query["newLeft"]), out var n) ? n : 0;
        _ = LoadAsync(cram: false);
    }

    // Review = cards due today (shuffled) + new cards up to today's limit. Cram = every card.
    async Task LoadAsync(bool cram)
    {
        ShowMessage("Loading...");
        try
        {
            var deck = await api.GetDeckAsync(deckId);
            DeckNameLabel.Text = deck.Deck.Name;

            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var cards = deck.Cards.Where(c => c.O.Count > 0 && c.A.Count == 1).ToList();

            IEnumerable<CardDto> picked;
            if (cram)
            {
                picked = cards.OrderBy(_ => Random.Shared.Next());
            }
            else
            {
                var due = cards
                    .Where(c => deck.Progress.TryGetValue(c.Id, out var p) && string.CompareOrdinal(p.D, today) <= 0)
                    .OrderBy(_ => Random.Shared.Next());
                var fresh = cards.Where(c => !deck.Progress.ContainsKey(c.Id)).Take(newLeft);
                picked = due.Concat(fresh);
            }

            questions = picked.Select(c => new Question
            {
                Id = c.Id,
                Tag = c.Tag,
                Text = c.Q,
                Options = c.O,
                CorrectIndex = c.A[0],
                Explanations = c.Ex,
                KeyPoint = c.Kp
            }).ToList();

            index = 0;
            againCount.Clear();

            if (questions.Count == 0)
            {
                ShowEnd("Nothing to review right now. Come back tomorrow, or cram the whole deck.");
                return;
            }

            ShowQuestion();
        }
        catch (Exception ex)
        {
            ShowMessage($"Can't reach server: {ex.Message}");
        }
    }

    void ShowQuestion()
    {
        question = questions[index];
        answered = false;

        StatusLabel.Text = $"{index + 1} / {questions.Count}";
        VerdictLabel.IsVisible = false;
        TagLabel.Text = question.Tag;
        TagChip.IsVisible = question.Tag != "";
        QuestionLabel.Text = question.Text;
        KeyPointBox.IsVisible = false;
        ErrorLabel.IsVisible = false;
        GradeLayout.IsVisible = false;
        EndLayout.IsVisible = false;

        HardButton.IsEnabled = true;
        GoodButton.IsEnabled = true;
        EasyButton.IsEnabled = true;

        OptionsLayout.Children.Clear();
        options.Clear();
        whyLabels.Clear();

        for (int i = 0; i < question.Options.Count; i++)
        {
            var option = CreateOption(i);
            OptionsLayout.Children.Add(option);
            options.Add(option);
        }
    }

    // One option = a rounded Border with "A." + text, and its explanation hidden underneath.
    Border CreateOption(int i)
    {
        var letter = new Label { Text = $"{(char)('A' + i)}.", Style = Res<Style>("OptionLetter") };
        var text = new Label { Text = question.Options[i], Style = Res<Style>("OptionText") };
        var why = new Label
        {
            Text = i < question.Explanations.Count ? question.Explanations[i] : "",
            Style = Res<Style>("OptionWhy"),
            IsVisible = false
        };
        whyLabels.Add(why);

        var grid = new Grid { ColumnSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(letter, 0, 0);
        grid.Add(text, 1, 0);
        grid.Add(why, 1, 1);

        var border = new Border { Style = Res<Style>("Option"), Content = grid };
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnOptionTapped;
        border.GestureRecognizers.Add(tap);

        // Hover highlight, only before the question is answered (afterwards the colors show right/wrong).
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => { if (!answered) Highlight(border, true); };
        pointer.PointerExited += (_, _) => { if (!answered) Highlight(border, false); };
        border.GestureRecognizers.Add(pointer);

        return border;
    }

    static void Highlight(Border border, bool on)
    {
        border.Stroke = on ? Theme("Acc") : Theme("Line");
        border.BackgroundColor = on ? Theme("Mist") : Theme("Card");
    }

    void OnOptionTapped(object? sender, TappedEventArgs e)
    {
        if (answered) return;
        answered = true;

        var clicked = (Border)sender!;
        Highlight(clicked, false);
        var correct = options[question.CorrectIndex];
        bool isRight = clicked == correct;

        correct.BackgroundColor = Theme("OkBg");
        correct.Stroke = Theme("Good");

        if (!isRight)
        {
            clicked.BackgroundColor = Theme("BadBg");
            clicked.Stroke = Theme("Bad");

            HardButton.IsEnabled = false;
            GoodButton.IsEnabled = false;
            EasyButton.IsEnabled = false;
        }

        foreach (var why in whyLabels)
            why.IsVisible = why.Text != "";

        VerdictLabel.Text = isRight ? "Correct" : "Not quite";
        VerdictLabel.TextColor = isRight ? Theme("Good") : Theme("Bad");
        VerdictLabel.IsVisible = true;

        KeyPointLabel.Text = question.KeyPoint;
        KeyPointBox.IsVisible = question.KeyPoint != "";
        GradeLayout.IsVisible = true;
    }

    async void OnGradeClicked(object? sender, EventArgs e)
    {
        int grade;
        if (sender == AgainButton) grade = 1;
        else if (sender == HardButton) grade = 3;
        else if (sender == GoodButton) grade = 4;
        else grade = 5;

        Debug.WriteLine($"Card {question.Id}: grade {grade}");

        GradeLayout.IsEnabled = false;
        try
        {
            await api.ReviewAsync(question.Id, grade);
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Save failed: {ex.Message}";
            ErrorLabel.IsVisible = true;
            GradeLayout.IsEnabled = true;
            return;
        }
        GradeLayout.IsEnabled = true;

        // Missed cards come back at the end of this session (up to 3 times).
        if (grade == 1)
        {
            againCount[question.Id] = againCount.GetValueOrDefault(question.Id) + 1;
            if (againCount[question.Id] <= MaxRepeats) questions.Add(question);
        }

        index++;

        if (index >= questions.Count)
        {
            ShowEnd($"Done! You reviewed {questions.Count} cards.");
            return;
        }

        ShowQuestion();
    }

    void ShowMessage(string message)
    {
        VerdictLabel.IsVisible = false;
        TagChip.IsVisible = false;
        QuestionLabel.Text = message;
        OptionsLayout.Children.Clear();
        KeyPointBox.IsVisible = false;
        ErrorLabel.IsVisible = false;
        GradeLayout.IsVisible = false;
        EndLayout.IsVisible = false;
    }

    void ShowEnd(string message)
    {
        ShowMessage(message);
        StatusLabel.Text = "";
        EndLayout.IsVisible = true;
    }

    async void OnCramClicked(object? sender, EventArgs e) => await LoadAsync(cram: true);

    async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");

    static T Res<T>(string key) => (T)Application.Current!.Resources[key];

    // Picks the light or dark version of a palette color, e.g. Theme("Good") -> LightGood / DarkGood.
    static Color Theme(string name)
    {
        var prefix = Application.Current!.RequestedTheme == AppTheme.Dark ? "Dark" : "Light";
        return Res<Color>(prefix + name);
    }
}
