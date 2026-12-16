
using ITS440FinalProject.Models;
using ITS440FinalProject.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ITS440FinalProject
{
    public partial class AdminCustomersPage : ContentPage
    {
        private readonly IUserService userService;
        private List<User> allCustomers = new();

        public AdminCustomersPage(IUserService userService)
        {
            InitializeComponent();

            this.userService = userService;

            LoadCustomersAsync();
        }

        private async void LoadCustomersAsync()
        {
            try
            {
                var currentUser = await userService.GetCurrentUserAsync();

                if (currentUser == null ||
                    !currentUser.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    await DisplayAlert("Access Denied",
                        "Only administrators can access customer management.",
                        "OK");

                    await Navigation.PopAsync();
                    return;
                }

                var users = await userService.GetAllUsersAsync();

                // Only display customer accounts, not administrators.
                allCustomers = users
                    .Where(user => user.Role.Equals(
                        "Client", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                CustomersCollectionView.ItemsSource = allCustomers;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error",
                    "Could not load customers: " + ex.Message,
                    "OK");
            }
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = e.NewTextValue?.Trim() ?? "";

            var filteredCustomers = allCustomers
                .Where(user =>
                    user.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                    user.Username.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                    user.Email.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            CustomersCollectionView.ItemsSource = filteredCustomers;
        }

        private async void OnDeleteCustomerClicked(object sender, EventArgs e)
        {
            if (sender is not Button button ||
                button.CommandParameter is not User customer)
            {
                return;
            }

            bool confirm = await DisplayAlert(
                "Delete Customer",
                $"Are you sure you want to delete {customer.Username}?",
                "Delete",
                "Cancel");

            if (!confirm)
            {
                return;
            }

            try
            {
                bool deleted = await userService.DeleteUserAsync(customer.ID);

                if (deleted)
                {
                    allCustomers.RemoveAll(user => user.ID == customer.ID);

                    OnSearchTextChanged(
                        CustomerSearchBar,
                        new TextChangedEventArgs(
                            CustomerSearchBar.Text,
                            CustomerSearchBar.Text));

                    await DisplayAlert(
                        "Customer Deleted",
                        "The customer account was successfully deleted.",
                        "OK");
                }
                else
                {
                    await DisplayAlert(
                        "Cannot Delete Customer",
                        "This customer may have existing orders or the account could not be found. Existing order history is protected.",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    "Error",
                    "Could not delete customer: " + ex.Message,
                    "OK");
            }
        }
    }
}
