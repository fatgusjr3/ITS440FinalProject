using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class ItemDetailsPage : ContentPage
{
    private readonly InventoryService itemService = new();

    public ItemDetailsPage(int itemId)
    {
        InitializeComponent();

        var item = itemService.GetItemById(itemId);

        if (item == null)
        {
            DisplayAlert(
                "Error",
                "Item could not be found.",
                "OK");

            return;
        }

        ItemImage.Source = item.Image;
        ItemName.Text = item.Name;
        ItemCategory.Text = item.Category;
        ItemDescription.Text = item.Description;
        ItemPrice.Text = item.Price.ToString("C");
        ItemQuantity.Text = item.Quantity.ToString();
    }

    private async void OnBackClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
