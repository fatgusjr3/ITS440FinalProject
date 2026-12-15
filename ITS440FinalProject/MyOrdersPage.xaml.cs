
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class MyOrdersPage : ContentPage
{
    private readonly IOrderService orderService;

    public MyOrdersPage(IOrderService orderService)
    {
        InitializeComponent();

        this.orderService = orderService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        List<Order> orders =
            await orderService.GetMyOrdersAsync();

        OrdersCollection.ItemsSource = orders;

        EmptyOrdersLabel.IsVisible = orders.Count == 0;
    }
}
