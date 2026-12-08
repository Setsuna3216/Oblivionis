namespace Oblivionis.App;

public partial class MainPage : ContentPage
{
    private bool answered = false;
    public MainPage()
    {
         InitializeComponent();
    }

    private void OnOptionClicked(object? sender, EventArgs e)
    {
        if (answered) return;
        answered = true;

        var clicked = (Button)sender!;

        OptionA.BackgroundColor = Colors.Green;
        OptionA.TextColor = Colors.White;

        if (clicked != OptionA)
        {
            clicked.BackgroundColor = Colors.Red;
            clicked.TextColor = Colors.White;
        }

        Explanation.IsVisible = true;
    }
}