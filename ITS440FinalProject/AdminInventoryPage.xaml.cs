
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class AdminInventoryPage : ContentPage
{
    private readonly IProductService productService;
    private readonly IUserService userService;

    private List<Product> allProducts = new();

    public AdminInventoryPage(
        IProductService productService,
        IUserService userService)
    {
        InitializeComponent();

        this.productService = productService;
        this.userService = userService;

        SizeChanged += OnPageSizeChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        allProducts = await productService.GetProductsAsync();
        ApplySearch(SearchEntry.Text);
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        if (Width <= 0)
            return;

        if (ItemsCollection.ItemsLayout is GridItemsLayout layout)
        {
            layout.Span = Width switch
            {
                < 500 => 1,
                < 850 => 2,
                < 1200 => 3,
                _ => 4
            };
        }
    }

    private void OnSearchTextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        ApplySearch(e.NewTextValue);
    }

    private void ApplySearch(string? searchText)
    {
        string search = searchText?.Trim() ?? "";

        var filtered = allProducts
            .Where(product =>
                product.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                ||
                product.Category.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();

        ItemsCollection.ItemsSource = filtered;
    }

    private async void OnItemTapped(
        object sender,
        TappedEventArgs e)
    {
        if (e.Parameter is int productId)
        {
            await Navigation.PushAsync(
                new AddEditProductPage(productService, productId));
        }
    }

    private async void OnDashboardClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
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
