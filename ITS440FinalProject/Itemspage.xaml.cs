using Microsoft.Extensions.DependencyInjection;
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class ItemsPage : ContentPage
{
    private readonly IProductService productService;
    private readonly IUserService userService;
    private readonly ICartService cartService;

    private List<Product> allProducts = new();

    public ItemsPage(
        IProductService productService,
        IUserService userService,
        ICartService cartService)
    {
        InitializeComponent();

        this.productService = productService;
        this.userService = userService;
        this.cartService = cartService;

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
                product.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                ||
                product.Category.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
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
                new ItemDetailsPage(productService, productId));
        }
    }

    private async void OnAddToCartClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            !int.TryParse(
                button.CommandParameter?.ToString(),
                out int productId))
            return;

        try
        {
            await cartService.AddToCartAsync(productId);

            await DisplayAlertAsync(
                "Added to Cart",
                "The product was added to your shopping cart.",
                "OK");
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlertAsync(
                "Unable to Add Item",
                ex.Message,
                "OK");
        }
    }

    private async void OnCartClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PushAsync(
            new CartPage(
                cartService,
                Handler.MauiContext!.Services
                    .GetRequiredService<ShippingCalculatorService>(),
                Handler.MauiContext!.Services
                    .GetRequiredService<IOrderService>()));
    }

    private async void OnOrdersClicked(
    object sender,
    EventArgs e)
    {
        IOrderService orderService =
            Handler.MauiContext!.Services
                .GetRequiredService<IOrderService>();

        await Navigation.PushAsync(
            new MyOrdersPage(orderService));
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
