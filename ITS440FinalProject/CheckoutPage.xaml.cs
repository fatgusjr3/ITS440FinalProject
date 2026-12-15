
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class CheckoutPage : ContentPage
{
    private readonly ICartService cartService;
    private readonly ShippingCalculatorService shippingService;
    private readonly IOrderService orderService;

    private bool shippingCalculated;

    public CheckoutPage(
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

        await LoadOrderSummaryAsync();
    }

    private async Task LoadOrderSummaryAsync()
    {
        List<CartItem> items = await cartService.GetCartItemsAsync();

        ItemCountLabel.Text =
            $"Items: {items.Sum(item => item.Quantity)}";

        SubtotalLabel.Text =
            items.Sum(item => item.Subtotal).ToString("C");

        if (items.Count == 0)
        {
            await DisplayAlert(
                "Empty Cart",
                "Your shopping cart is empty.",
                "OK");

            await Navigation.PopAsync();
        }
    }

    private async void OnCalculateShippingClicked(
        object sender,
        EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        ShippingResultCard.IsVisible = false;
        PlaceOrderButton.IsEnabled = false;
        shippingCalculated = false;

        string street = StreetEntry.Text?.Trim() ?? "";
        string city = CityEntry.Text?.Trim() ?? "";
        string state = StateEntry.Text?.Trim() ?? "";
        string zip = ZipEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(street) ||
            string.IsNullOrWhiteSpace(city) ||
            string.IsNullOrWhiteSpace(state) ||
            string.IsNullOrWhiteSpace(zip))
        {
            ErrorLabel.Text =
                "Please complete all delivery address fields.";

            ErrorLabel.IsVisible = true;
            return;
        }

        string destination =
            $"{street}, {city}, {state} {zip}";

        try
        {
            PlaceOrderButton.IsEnabled = false;

            string estimate =
                await shippingService.CalculateDeliveryEstimateAsync(
                    destination);

            DeliveryEstimateLabel.Text = estimate;

            ShippingResultCard.IsVisible = true;

            shippingCalculated = true;
            PlaceOrderButton.IsEnabled = true;
        }
        catch (ArgumentException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        catch (HttpRequestException)
        {
            ErrorLabel.Text =
                "Unable to contact the address service. Please check your internet connection and try again.";

            ErrorLabel.IsVisible = true;
        }
        catch (Exception)
        {
            ErrorLabel.Text =
                "Something went wrong calculating delivery. Please try again.";

            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnPlaceOrderClicked(
    object sender,
    EventArgs e)
    {
        if (!shippingCalculated)
        {
            await DisplayAlert(
                "Shipping Required",
                "Please calculate your delivery estimate first.",
                "OK");

            return;
        }

        string address =
            $"{StreetEntry.Text.Trim()}, " +
            $"{CityEntry.Text.Trim()}, " +
            $"{StateEntry.Text.Trim()} {ZipEntry.Text.Trim()}";

        PlaceOrderButton.IsEnabled = false;

        try
        {
            Order order = await orderService.PlaceOrderAsync(
                address,
                DeliveryEstimateLabel.Text);

            await DisplayAlert(
                "Order Placed!",
                $"Your order #{order.OrderID} has been placed successfully!\n\n" +
                $"Total: {order.Total:C}\n" +
                $"Delivery: {order.DeliveryEstimate}",
                "OK");

            await Navigation.PopAsync();
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert(
                "Unable to Place Order",
                ex.Message,
                "OK");
        }
        catch (Exception)
        {
            await DisplayAlert(
                "Order Error",
                "Something went wrong placing your order. Please try again.",
                "OK");
        }
        finally
        {
            PlaceOrderButton.IsEnabled = true;
        }
    }
}
