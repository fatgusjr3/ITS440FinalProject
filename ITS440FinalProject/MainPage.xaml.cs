
using ITS440FinalProject.Services;

namespace ITS440FinalProject
{
    public partial class MainPage : ContentPage
    {
        private readonly ICartService cartService;
        private readonly IUserService userService;
        private readonly IProductService productService;

        public MainPage(
            ICartService cartService,
            IUserService userService,
            IProductService productService)
        {
            InitializeComponent();

            this.cartService = cartService;
            this.userService = userService;
            this.productService = productService;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            string username = UsernameEntry.Text?.Trim() ?? "";
            string password = PasswordEntry.Text ?? "";

            var user = await userService.LoginAsync(username, password);

            if (user == null)
            {
                ErrorLabel.Text = "Invalid username or password.";
                return;
            }

            ErrorLabel.Text = "";

            if (user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                await Navigation.PushAsync(
                    new AdminDashboardPage(productService, userService));
            }
            else
            {
                await Navigation.PushAsync(
                    new ItemsPage(productService, userService, cartService));
            }
        }

        private async void OnCreateAccountClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new CreateUserPage(userService));

        }
    }
}
