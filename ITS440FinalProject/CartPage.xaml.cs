
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class CartPage : ContentPage
{
    private readonly ICartService cartService;
    private readonly ShippingCalculatorService shippingService;
    private readonly IOrderService orderService;

    public CartPage(
    ICartService cartService,
    ShippingCalculatorService shippingService,
    IOrderService orderService)
    {
        InitializeComponent();

        this.cartService = cartService;
        this.shippingService = shippingService;
        this.orderService = orderService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshCartAsync();
    }

    private async Task RefreshCartAsync()
    {
        List<CartItem> items = await cartService.GetCartItemsAsync();

        CartCollection.ItemsSource = items;

        decimal subtotal = items.Sum(item => item.Subtotal);

        SubtotalLabel.Text = subtotal.ToString("C");
    }

    private async void OnIncreaseClicked(
        object sender,
        EventArgs e)
    {
        if (!TryGetProductId(sender, out int productId))
            return;

        CartItem? item = (await cartService.GetCartItemsAsync())
            .FirstOrDefault(x => x.Product.ID == productId);

        if (item == null)
            return;

        try
        {
            await cartService.UpdateQuantityAsync(
                productId,
                item.Quantity + 1);

            await RefreshCartAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlertAsync("Quantity Limit", ex.Message, "OK");
        }
    }

    private async void OnDecreaseClicked(
        object sender,
        EventArgs e)
    {
        if (!TryGetProductId(sender, out int productId))
            return;

        CartItem? item = (await cartService.GetCartItemsAsync())
            .FirstOrDefault(x => x.Product.ID == productId);

        if (item == null)
            return;

        if (item.Quantity <= 1)
        {
            await cartService.RemoveItemAsync(productId);
        }
        else
        {
            await cartService.UpdateQuantityAsync(
                productId,
                item.Quantity - 1);
        }

        await RefreshCartAsync();
    }

    private async void OnRemoveClicked(
        object sender,
        EventArgs e)
    {
        if (!TryGetProductId(sender, out int productId))
            return;

        await cartService.RemoveItemAsync(productId);
        await RefreshCartAsync();
    }

    private bool TryGetProductId(
        object sender,
        out int productId)
    {
        productId = 0;

        return sender is Button button &&
            int.TryParse(
                button.CommandParameter?.ToString(),
                out productId);
    }

    private async void OnCheckoutClicked(
        object sender,
        EventArgs e)
    {
        List<CartItem> items = await cartService.GetCartItemsAsync();

        if (items.Count == 0)
        {
            await DisplayAlertAsync(
                "Empty Cart",
                "Please add products before checking out.",
                "OK");

            return;
        }

        await Navigation.PushAsync(
            new CheckoutPage(
                cartService,
                shippingService,
                orderService));
    }

    private async void OnContinueShoppingClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
