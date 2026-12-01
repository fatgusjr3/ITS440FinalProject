
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class ItemsPage : ContentPage
{
    private readonly InventoryService itemService = new();

    private List<Inventory> allItems = new();

    public ItemsPage()
    {
        InitializeComponent();

        allItems = itemService.GetItems();

        ItemsCollection.ItemsSource = allItems;

        SizeChanged += OnPageSizeChanged;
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
        string search = e.NewTextValue ?? "";

        var filtered = allItems
            .Where(item =>
                item.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)
                ||
                item.Category.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        ItemsCollection.ItemsSource = filtered;
    }

    private async void OnItemTapped(
        object sender,
        TappedEventArgs e)
    {
        if (e.Parameter is int itemId)
        {
            await Navigation.PushAsync(
                new ItemDetailsPage(itemId));
        }
    }

    private async void OnLogoutClicked(
        object sender,
        EventArgs e)
    {
        bool confirm = await DisplayAlert(
            "Logout",
            "Are you sure you want to log out?",
            "Yes",
            "No");

        if (confirm)
        {
            await Navigation.PopToRootAsync();
        }
    }
}
