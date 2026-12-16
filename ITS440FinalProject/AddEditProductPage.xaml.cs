
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;
using System.Globalization;

namespace ITS440FinalProject;

public partial class AddEditProductPage : ContentPage
{
    private readonly IProductService productService;
    private readonly int? productId;

    public AddEditProductPage(IProductService productService)
    {
        InitializeComponent();

        this.productService = productService;

        PageTitle.Text = "ADD NEW ITEM";
        RemoveButton.IsVisible = false;
    }

    public AddEditProductPage(
        IProductService productService,
        int productId)
    {
        InitializeComponent();

        this.productService = productService;
        this.productId = productId;

        PageTitle.Text = "EDIT ITEM";
        RemoveButton.IsVisible = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (productId.HasValue)
        {
            await LoadProductAsync(productId.Value);
        }
    }

    private async Task LoadProductAsync(int id)
    {
        Product? product = await productService.GetProductByIdAsync(id);

        if (product == null)
        {
            await DisplayAlertAsync(
                "Error",
                "Product could not be found.",
                "OK");

            await Navigation.PopAsync();
            return;
        }

        NameEntry.Text = product.Name;
        CategoryEntry.Text = product.Category;
        PriceEntry.Text = product.Price.ToString(CultureInfo.InvariantCulture);
        StockEntry.Text = product.Stock.ToString();
        DescriptionEditor.Text = product.Description;
        ImageEntry.Text = product.ImageURL;
    }

    private async void OnSaveClicked(
        object sender,
        EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";
        string category = CategoryEntry.Text?.Trim() ?? "";
        string description = DescriptionEditor.Text?.Trim() ?? "";
        string image = ImageEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(category))
        {
            await DisplayAlertAsync(
                "Missing Information",
                "Please enter a product name and category.",
                "OK");

            return;
        }

        if (!decimal.TryParse(
            PriceEntry.Text,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out decimal price) || price < 0)
        {
            await DisplayAlertAsync(
                "Invalid Price",
                "Please enter a valid price greater than or equal to zero.",
                "OK");

            return;
        }

        if (!int.TryParse(StockEntry.Text, out int stock) || stock < 0)
        {
            await DisplayAlertAsync(
                "Invalid Stock",
                "Please enter a valid stock quantity greater than or equal to zero.",
                "OK");

            return;
        }

        Product product;

        if (productId.HasValue)
        {
            Product? existingProduct =
                await productService.GetProductByIdAsync(productId.Value);

            if (existingProduct == null)
            {
                await DisplayAlertAsync(
                    "Error",
                    "This product no longer exists.",
                    "OK");

                return;
            }

            product = existingProduct;
        }
        else
        {
            product = new Product();
        }

        product.Name = name;
        product.Category = category;
        product.Description = description;
        product.Price = price;
        product.Stock = stock;
        product.ImageURL = image;

        if (productId.HasValue)
        {
            bool updated = await productService.UpdateProductAsync(product);

            if (!updated)
            {
                await DisplayAlertAsync(
                    "Error",
                    "The product could not be updated.",
                    "OK");

                return;
            }
        }
        else
        {
            await productService.AddProductAsync(product);
        }

        await DisplayAlertAsync(
            "Success",
            productId.HasValue
                ? "Product updated successfully."
                : "Product added successfully.",
            "OK");

        await Navigation.PopAsync();
    }

    private async void OnRemoveClicked(
        object sender,
        EventArgs e)
    {
        if (!productId.HasValue)
            return;

        bool confirm = await DisplayAlertAsync(
            "Remove Product",
            "Are you sure you want to remove this item? This action cannot be undone.",
            "Yes, Remove",
            "Cancel");

        if (!confirm)
            return;

        bool deleted = await productService.DeleteProductAsync(productId.Value);

        if (!deleted)
        {
            await DisplayAlertAsync(
                "Error",
                "The product could not be removed.",
                "OK");

            return;
        }

        await DisplayAlertAsync(
            "Removed",
            "The product was successfully removed.",
            "OK");

        await Navigation.PopAsync();
    }

    private async void OnCancelClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
