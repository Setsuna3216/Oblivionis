namespace Oblivionis.App;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
         InitializeComponent();
    }

    private void OnOptionClicked(object? sender, EventArgs e)
    {
        var clicked = (Button)sender!;

        OptionA.BackgroundColor = Colors.Green;

        if (clicked != OptionA)
        {
            clicked.BackgroundColor = Colors.Red;
        }
    }
}