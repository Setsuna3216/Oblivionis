using Oblivionis.App.Services;

namespace Oblivionis.App;

public partial class LoginPage : ContentPage
{
    const string DefaultServer = "https://oblivionis-hdcrcmcvbpbqc4bk.westus3-01.azurewebsites.net";

    readonly ApiService api;

    public LoginPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;

        ServerEntry.Text = Preferences.Get("server", DefaultServer);
        UsernameEntry.Text = Preferences.Get("username", "");
        RememberCheck.IsChecked = Preferences.Get("remember", true);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!string.IsNullOrEmpty(UsernameEntry.Text)) PasswordEntry.Focus();
        else UsernameEntry.Focus();
    }

    async void OnLoginClicked(object? sender, EventArgs e) => await SignInAsync(register: false);

    async void OnRegisterClicked(object? sender, EventArgs e) => await SignInAsync(register: true);

    async Task SignInAsync(bool register)
    {
        var server = ServerEntry.Text?.Trim() ?? "";
        var username = UsernameEntry.Text?.Trim() ?? "";
        var password = PasswordEntry.Text ?? "";

        if (server == "" || username == "" || password == "")
        {
            ShowError("Enter the server, a username and a password.");
            return;
        }

        ErrorLabel.IsVisible = false;
        LoginButton.IsEnabled = false;
        RegisterButton.IsEnabled = false;

        try
        {
            api.Connect(server);

            if (register) await api.RegisterAsync(username, password);
            else await api.LoginAsync(username, password);

            SaveLogin(server, username);
            PasswordEntry.Text = "";
            await Shell.Current.GoToAsync("//decks");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            LoginButton.IsEnabled = true;
            RegisterButton.IsEnabled = true;
        }
    }

    // Stores the server and username on this device. The password is never stored.
    void SaveLogin(string server, string username)
    {
        Preferences.Set("server", server);
        Preferences.Set("remember", RememberCheck.IsChecked);
        if (RememberCheck.IsChecked) Preferences.Set("username", username);
        else Preferences.Remove("username");
    }

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}