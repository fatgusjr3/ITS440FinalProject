using ITS440FinalProject.Services;

using ITS440FinalProject.Models;


namespace ITS440FinalProject;

public partial class CreateUserPage : ContentPage
{
    private readonly IUserService userService;
    public CreateUserPage(IUserService userService)
    {
        InitializeComponent();
        this.userService = userService;
    }
    private static string? Validate(string name, string username, string email, string password, string confirm)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return "Please fill in every field.";
        }

        if (username.Length < 3)
        {
            return "Username must be at least 3 characters.";
        }

        if (password.Length < 6)
        {
            return "Password must be at least 6 characters.";
        }

        if (password != confirm)
        {
            return "Passwords do not match.";
        }

        return null;
    }

    private async void OnCreateClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string name = NameEntry.Text?.Trim() ?? ""; // Get the parameters from their respective fields, trim whitespace, and use an empty string if null
        string username = UsernameEntry.Text?.Trim() ?? "";
        string email = EmailEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";
        string confirm = ConfirmEntry.Text ?? "";

        string? error = Validate(name, username, email, password, confirm);
        if (error != null)
        {
            ShowError(error);
            return;
        }

        CreateButton.IsEnabled = false;

        try
        {
            await userService.CreateUserAsync(
                new User { Name = name, Username = username, Email = email, Role = "Client" }, password);

            await DisplayAlertAsync("Account Created",
                "Your account has been created successfully. You can now sign in.",
                "OK");

            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);

        }
        catch (Exception)
        {
            ShowError("Something went wrong creating your account. Please try again.");
        }
        finally
        {
            CreateButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

}