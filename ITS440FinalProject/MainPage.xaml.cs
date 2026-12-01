namespace ITS440FinalProject
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private async void OnLoginClicked(
            object sender,
            EventArgs e)
        {
            string username = UsernameEntry.Text ?? "";
            string password = PasswordEntry.Text ?? "";

            // Temporary development login only.
            if (username == "admin" && password == "1234")
            {
                ErrorLabel.Text = "";

                await Navigation.PushAsync(new ItemsPage());
            }
            else
            {
                ErrorLabel.Text = "Invalid username or password.";
            }
        }
    }
}
