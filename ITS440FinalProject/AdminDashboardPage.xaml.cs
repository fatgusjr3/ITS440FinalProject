
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class AdminDashboardPage : ContentPage
{
    private readonly IProductService productService;
    private readonly IUserService userService;

    public AdminDashboardPage(
        IProductService productService,
        IUserService userService)
    {
        InitializeComponent();

        this.productService = productService;
        this.userService = userService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        List<Product> products = await productService.GetProductsAsync();

        var currentUser = await userService.GetCurrentUserAsync();

        if (currentUser != null)
        {
            WelcomeLabel.Text = $"Welcome, {currentUser.Name}";
        }

        TotalProductsLabel.Text = products.Count.ToString();

        LowStockLabel.Text = products.Count(p =>
            p.Stock > 0 && p.Stock <= 5).ToString();

        OutOfStockLabel.Text = products.Count(p =>
            p.Stock <= 0).ToString();

        CategoriesLabel.Text = products
            .Select(p => p.Category)
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count()
            .ToString();
    }
    private async void OnAddItemClicked(
    object sender,
    EventArgs e)
    {
        await Navigation.PushAsync(
            new AddEditProductPage(productService));
    }
    private async void OnInventoryClicked(
    object sender,
    EventArgs e)
    {
        await Navigation.PushAsync(
            new AdminInventoryPage(productService, userService));
    }

    private async void OnOrdersClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            IOrderService orderService =
                Handler.MauiContext!.Services
                    .GetRequiredService<IOrderService>();

            await Navigation.PushAsync(
                new AdminOrdersPage(orderService, userService));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Orders Error",
                ex.Message,
                "OK");
        }
    }

    private async void OnCustomersClicked(
        object sender,
        EventArgs e)
    {
        await DisplayAlertAsync(
            "Coming Soon",
            "Customer management will be added later.",
            "OK");
    }


    private async void OnLogoutClicked(
        object sender,
        EventArgs e)
    {
        bool confirm = await DisplayAlertAsync(
            "Logout",
            "Are you sure you want to log out?",
            "Yes",
            "No");

        if (confirm)
        {
            await userService.LogoutAsync();
            await Navigation.PopToRootAsync();
        }
    }
}
