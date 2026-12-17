namespace Oblivionis.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Pages that are pushed on top of the deck list instead of being top-level.
        Routing.RegisterRoute("study", typeof(MainPage));
        Routing.RegisterRoute("import", typeof(ImportPage));
    }
}
