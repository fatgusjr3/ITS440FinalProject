
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class CheckoutPage : ContentPage
{
    private readonly ICartService cartService;
    private readonly ShippingCalculatorService shippingService;
    private readonly IOrderService orderService;

    private bool shippingCalculated;
    private Address? deliveryAddress;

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
            await DisplayAlertAsync(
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
        deliveryAddress = null;

        var address = new Address
        {
            Street = StreetEntry.Text?.Trim() ?? "",
            City = CityEntry.Text?.Trim() ?? "",
            State = StateEntry.Text?.Trim() ?? "",
            PostalCode = ZipEntry.Text?.Trim() ?? ""
        };

        if (string.IsNullOrWhiteSpace(address.Street) ||
            string.IsNullOrWhiteSpace(address.City) ||
            string.IsNullOrWhiteSpace(address.State) ||
            string.IsNullOrWhiteSpace(address.PostalCode))
        {
            ErrorLabel.Text =
                "Please complete all delivery address fields.";

            ErrorLabel.IsVisible = true;
            return;
        }

        string destination =
            $"{address.Street}, {address.City}, {address.State} {address.PostalCode}";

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
            PlaceOrderButton.BackgroundColor = Color.FromArgb("#C62828");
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
            await DisplayAlertAsync(
                "Shipping Required",
                "Please calculate your delivery estimate first.",
                "OK");

            return;
        }

        deliveryAddress = new Address
        {
            Street = StreetEntry.Text?.Trim() ?? "",
            City = CityEntry.Text?.Trim() ?? "",
            State = StateEntry.Text?.Trim() ?? "",
            PostalCode = ZipEntry.Text?.Trim() ?? ""
        };

        PlaceOrderButton.IsEnabled = false;

        try
        {
            Order order = await orderService.PlaceOrderAsync(
                deliveryAddress,
                DeliveryEstimateLabel.Text);

            await DisplayAlertAsync(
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
            await DisplayAlertAsync(
                "Unable to Place Order",
                ex.Message,
                "OK");
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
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
