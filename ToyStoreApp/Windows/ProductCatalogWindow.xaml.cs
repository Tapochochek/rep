using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;
using ToyStoreApp.BusinessLogic;

namespace ToyStoreApp.Windows
{
    public partial class ProductCatalogWindow : Window
    {
        private readonly User _currentUser;
        private int? _selectedProductId;

        public ProductCatalogWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            ConfigureForRole();
            LoadSuppliersFilter();
            RefreshProducts();
        }

        private void ConfigureForRole()
        {
            UserText.Text = _currentUser.FullName;
            RoleText.Text = $"({_currentUser.RoleName})";
            Title = $"ООО «МирИгрушек» — Список товаров [{_currentUser.RoleName}]";

            bool isManagerOrAdmin = _currentUser.RoleName is "Менеджер" or "Администратор";
            bool isAdmin          = _currentUser.RoleName == "Администратор";

            SearchPanel.Visibility = isManagerOrAdmin ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = isManagerOrAdmin ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility    = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadSuppliersFilter()
        {
            if (SupplierBox == null) return;
            SupplierBox.Items.Clear();
            SupplierBox.Items.Add("Все поставщики");
            foreach (var s in DbManager.GetSuppliers())
                SupplierBox.Items.Add(s.Name);
            SupplierBox.SelectedIndex = 0;
        }

        public void RefreshProducts()
        {
            if (ProductsList == null) return;

            string? search   = SearchBox?.Text?.Trim();
            string? supplier = SupplierBox?.SelectedItem as string;
            if (supplier == "Все поставщики") supplier = null;
            string sortMode  = (SortBox?.SelectedItem as ComboBoxItem)?.Tag as string ?? "none";

            ProductsList.ItemsSource = ProductManager.GetFiltered(search, supplier, sortMode);
        }

        private void Search_Changed(object sender, TextChangedEventArgs e) => RefreshProducts();
        private void Filter_Changed(object sender, SelectionChangedEventArgs e) => RefreshProducts();

        private void ProductCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Border border) return;
            if (border.Tag is not int productId) return;

            _selectedProductId = productId;

            if (_currentUser.RoleName == "Администратор")
                OpenEditWindow(productId);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductFormWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var w = new ProductFormWindow(productId: null) { Owner = this };
            w.Closed += (_, _) => RefreshProducts();
            w.Show();
        }

        private void OpenEditWindow(int productId)
        {
            if (ProductFormWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var w = new ProductFormWindow(productId) { Owner = this };
            w.Closed += (_, _) => RefreshProducts();
            w.Show();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProductId == null)
            {
                MessageBox.Show("Выберите товар, кликнув по карточке.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ProductManager.CanDelete(_selectedProductId.Value))
            {
                MessageBox.Show(
                    "Этот товар входит в состав заказа и не может быть удалён.\n" +
                    "Сначала удалите заказы, содержащие этот товар.",
                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var res = MessageBox.Show("Удалить выбранный товар? Действие необратимо.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;

            try
            {
                ProductManager.Delete(_selectedProductId.Value);
                _selectedProductId = null;
                RefreshProducts();
                MessageBox.Show("Товар успешно удалён.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить товар.\nПричина: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            var w = new OrderCatalogWindow(_currentUser) { Owner = this };
            w.Show();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new AuthWindow().Show();
            Close();
        }
    }
}
