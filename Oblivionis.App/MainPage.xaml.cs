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
    List<Button> buttons = new();

    public MainPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (questions.Count > 0) return;

        QuestionLabel.Text = "Loading...";
        try
        {
            var cards = await api.GetCardsAsync("az900-q");

            questions = cards
                .Where(c => c.O.Count > 0 && c.A.Count == 1)
                .Select(c => new Question
                {
                    Id = c.Id,
                    Text = c.Q,
                    Options = c.O,
                    CorrectIndex = c.A[0],
                    Explanation = c.Ex.Count > c.A[0] ? c.Ex[c.A[0]] : c.Kp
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

        OptionsLayout.Children.Clear();
        buttons.Clear();

        QuestionLabel.Text = $"{index + 1}/{questions.Count}  {question.Text}";
        ExplanationLabel.IsVisible = false;
        GradeLayout.IsVisible = false;

        HardButton.IsEnabled = true;
        GoodButton.IsEnabled = true;
        EasyButton.IsEnabled = true;

        for (int i = 0; i < question.Options.Count; i++)
        {
            char letter = (char)('A' + i);
            var button = new Button { Text = $"{letter}. {question.Options[i]}" };
            button.Clicked += OnOptionClicked;
            OptionsLayout.Children.Add(button);
            buttons.Add(button);
        }
    }

    void OnOptionClicked(object? sender, EventArgs e)
    {
        if (answered) return;
        answered = true;

        var clicked = (Button)sender!;
        var correct = buttons[question.CorrectIndex];

        correct.BackgroundColor = Colors.Green;
        correct.TextColor = Colors.White;

        if (clicked != correct)
        {
            clicked.BackgroundColor = Colors.Red;
            clicked.TextColor = Colors.White;

            HardButton.IsEnabled = false;
            GoodButton.IsEnabled = false;
            EasyButton.IsEnabled = false;
        }

        ExplanationLabel.Text = question.Explanation;
        ExplanationLabel.IsVisible = true;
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
            ExplanationLabel.Text = $"Save failed: {ex.Message}";
            GradeLayout.IsEnabled = true;
            return;
        }
        GradeLayout.IsEnabled = true;

        index++;

        if (index >= questions.Count)
        {
            QuestionLabel.Text = "Done!";
            OptionsLayout.Children.Clear();
            buttons.Clear();
            ExplanationLabel.IsVisible = false;
            GradeLayout.IsVisible = false;
            return;
        }

        ShowQuestion();
    }
}