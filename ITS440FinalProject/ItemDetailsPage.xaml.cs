
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;

namespace ITS440FinalProject;

public partial class ItemDetailsPage : ContentPage
{
    private readonly IProductService productService;
    private readonly int productId;

    public ItemDetailsPage(
        IProductService productService,
        int productId)
    {
        InitializeComponent();

        this.productService = productService;
        this.productId = productId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        Product? product = await productService.GetProductByIdAsync(productId);

        if (product == null)
        {
            await DisplayAlertAsync(
                "Error",
                "Product could not be found.",
                "OK");

            await Navigation.PopAsync();
            return;
        }

        ItemImage.Source = product.ImageURL;
        ItemName.Text = product.Name;
        ItemCategory.Text = product.Category;
        ItemDescription.Text = product.Description;
        ItemPrice.Text = product.Price.ToString("C");
        ItemQuantity.Text = product.Stock.ToString();
    }

    private async void OnBackClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
