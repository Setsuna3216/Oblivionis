using Oblivionis.App.Services;

namespace Oblivionis.App;

public partial class LoginPage : ContentPage
{
    readonly ApiService api;

    public LoginPage(ApiService api)
    {
        InitializeComponent();
        this.api = api;
    }

    async void OnLoginClicked(object? sender, EventArgs e) => await SignInAsync(register: false);

    async void OnRegisterClicked(object? sender, EventArgs e) => await SignInAsync(register: true);

    async Task SignInAsync(bool register)
    {
        var username = UsernameEntry.Text?.Trim() ?? "";
        var password = PasswordEntry.Text ?? "";

        if (username == "" || password == "")
        {
            ShowError("Enter a username and password.");
            return;
        }

        ErrorLabel.IsVisible = false;
        LoginButton.IsEnabled = false;
        RegisterButton.IsEnabled = false;

        try
        {
            api.Connect(ServerEntry.Text.Trim());

            if (register) await api.RegisterAsync(username, password);
            else await api.LoginAsync(username, password);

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

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
