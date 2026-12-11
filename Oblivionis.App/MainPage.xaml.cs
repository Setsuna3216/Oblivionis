using Oblivionis.App.Models;

namespace Oblivionis.App;

public partial class MainPage : ContentPage
{
    private bool answered = false;
    private List<Button> buttons = new();


    private Question question = new()
    {
        Text = "A client with emphysema has ABGs: pH 7.25, PaCO2 55, HCO3 26. Interpretation?",
        Options = new()
        {
            "Respiratory acidosis, uncompensated, with hypoxemia",
            "Metabolic acidosis, partially compensated",
            "Respiratory alkalosis, uncompensated",
            "Respiratory acidosis, fully compensated"
        },
        CorrectIndex = 0,
        Explanation = "Correct answer: A. pH 7.25 < 7.35 → acidosis. PaCO2 55 > 45 → respiratory cause. HCO3 26 is within the normal range (22–26) → no metabolic compensation yet, so it is uncompensated."
    };

    public MainPage()
    {
        InitializeComponent();

        QuestionLabel.Text = question.Text;
     
        for (int i = 0; i < question.Options.Count; i++)
        {
            char letter = (char)('A' + i);

            var button = new Button { Text = $"{letter}. {question.Options[i]}" };
            
            button.Clicked += OnOptionClicked;
            OptionsLayout.Children.Add(button);
            buttons.Add(button);
          
        }
        Explanation.Text = question.Explanation;
        

    }

    private void OnOptionClicked(object? sender, EventArgs e)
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
        }

        Explanation.IsVisible = true;
    }
}