
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class AdminOrdersPage : ContentPage
{
    private readonly IOrderService orderService;
    private readonly IUserService userService;

    private List<Order> allOrders = new();

    public AdminOrdersPage(
        IOrderService orderService,
        IUserService userService)
    {
        InitializeComponent();

        this.orderService = orderService;
        this.userService = userService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        try
        {
            allOrders = await orderService.GetAllOrdersAsync();

            OrdersCollection.ItemsSource = allOrders;

            EmptyOrdersLabel.IsVisible = allOrders.Count == 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            await DisplayAlertAsync(
                "Access Denied",
                ex.Message,
                "OK");

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Loading Error",
                $"Unable to load customer orders.\n\n{ex.Message}",
                "OK");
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

    private async void OnSaveChangesClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            !int.TryParse(
                button.CommandParameter?.ToString(),
                out int orderId))
        {
            return;
        }

        Order? order = allOrders.FirstOrDefault(
            item => item.OrderID == orderId);

        if (order == null)
            return;

        if (order.Items.Any(item => item.Quantity <= 0))
        {
            await DisplayAlertAsync(
                "Invalid Quantity",
                "All product quantities must be greater than zero.",
                "OK");

            return;
        }

        button.IsEnabled = false;

        try
        {
            bool updated =
                await orderService.UpdateOrderQuantitiesAsync(
                    orderId,
                    order.Items);

            if (!updated)
            {
                await DisplayAlertAsync(
                    "Order Not Found",
                    "This order could not be found.",
                    "OK");

                await LoadOrdersAsync();
                return;
            }

            await DisplayAlertAsync(
                "Order Updated",
                $"Order #{orderId} was updated successfully.",
                "OK");

            await LoadOrdersAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Update Error",
                ex.Message,
                "OK");

            await LoadOrdersAsync();
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void OnDeleteOrderClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            !int.TryParse(
                button.CommandParameter?.ToString(),
                out int orderId))
        {
            return;
        }

        bool confirm = await DisplayAlertAsync(
            "Delete Order",
            $"Are you sure you want to permanently delete order #{orderId}?\n\n" +
            "The ordered products will be returned to inventory.",
            "Delete",
            "Cancel");

        if (!confirm)
            return;

        button.IsEnabled = false;

        try
        {
            bool deleted =
                await orderService.DeleteOrderAsync(orderId);

            if (!deleted)
            {
                await DisplayAlertAsync(
                    "Order Not Found",
                    "This order could not be found.",
                    "OK");
            }
            else
            {
                await DisplayAlertAsync(
                    "Order Deleted",
                    $"Order #{orderId} was deleted successfully.",
                    "OK");
            }

            await LoadOrdersAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Delete Error",
                ex.Message,
                "OK");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}
