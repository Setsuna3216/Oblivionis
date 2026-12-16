using System.Diagnostics;
using Oblivionis.App.Models;
using Oblivionis.App.Services;

namespace Oblivionis.App;

public partial class MainPage : ContentPage
{
    readonly ApiService api;
    List<Question> questions = new();

    int index = 0;
    Question question = new();
    bool answered = false;
    List<Border> options = new();
    List<Label> whyLabels = new();

    public MainPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;

        // Keep the content at most 760 wide and centered, like the web version.
        SizeChanged += (_, _) =>
        {
            var width = Math.Min(760, Width - 32);
            if (width <= 0) return;
            Body.WidthRequest = width;
            HeaderBody.WidthRequest = width;
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (questions.Count > 0) return;

        StatusLabel.Text = $"Signed in as {api.Username}";
        QuestionLabel.Text = "Loading...";
        try
        {
            var cards = await api.GetCardsAsync("az900-q");

            questions = cards
                .Where(c => c.O.Count > 0 && c.A.Count == 1)
                .Select(c => new Question
                {
                    Id = c.Id,
                    Tag = c.Tag,
                    Text = c.Q,
                    Options = c.O,
                    CorrectIndex = c.A[0],
                    Explanations = c.Ex,
                    KeyPoint = c.Kp
                })
                .ToList();

            if (questions.Count == 0)
            {
                QuestionLabel.Text = "No questions in this deck.";
                return;
            }

            ShowQuestion();
        }
        catch (Exception ex)
        {
            QuestionLabel.Text = $"Can't reach server: {ex.Message}";
        }
    }

    void ShowQuestion()
    {
        question = questions[index];
        answered = false;

        StatusLabel.Text = $"Signed in as {api.Username} · {index + 1} / {questions.Count}";
        VerdictLabel.IsVisible = false;
        TagLabel.Text = question.Tag;
        TagChip.IsVisible = question.Tag != "";
        QuestionLabel.Text = question.Text;
        KeyPointBox.IsVisible = false;
        ErrorLabel.IsVisible = false;
        GradeLayout.IsVisible = false;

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
        return border;
    }

    void OnOptionTapped(object? sender, TappedEventArgs e)
    {
        if (answered) return;
        answered = true;

        var clicked = (Border)sender!;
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

        Debug.WriteLine($"Question {index + 1}: grade {grade}");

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

        index++;

        if (index >= questions.Count)
        {
            StatusLabel.Text = $"Signed in as {api.Username}";
            VerdictLabel.IsVisible = false;
            TagChip.IsVisible = false;
            QuestionLabel.Text = "Done!";
            OptionsLayout.Children.Clear();
            KeyPointBox.IsVisible = false;
            GradeLayout.IsVisible = false;
            return;
        }

        ShowQuestion();
    }

    static T Res<T>(string key) => (T)Application.Current!.Resources[key];

    // Picks the light or dark version of a palette color, e.g. Theme("Good") -> LightGood / DarkGood.
    static Color Theme(string name)
    {
        var prefix = Application.Current!.RequestedTheme == AppTheme.Dark ? "Dark" : "Light";
        return Res<Color>(prefix + name);
    }
}
