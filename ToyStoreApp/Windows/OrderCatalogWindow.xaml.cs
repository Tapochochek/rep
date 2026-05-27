using System;
using System.Windows;
using System.Windows.Input;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.Windows
{
    
    public partial class OrderCatalogWindow : Window
    {
        private readonly User _currentUser;
        private int? _selectedOrderId;

        public OrderCatalogWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            UserText.Text = user.FullName;
            Title = $"Заказы [{user.RoleName}]";

            
            ActionsBar.Visibility = user.RoleName == "Администратор"
                ? Visibility.Visible : Visibility.Collapsed;

            RefreshOrders();
        }

        public void RefreshOrders()
        {
            if (OrdersList == null) return;
            OrdersList.ItemsSource = DbManager.GetOrders();
        }

        
        private void OrderCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not System.Windows.Controls.Border border) return;
            if (border.Tag is not int orderId) return;
            _selectedOrderId = orderId;

            border.Background = (System.Windows.Media.Brush)FindResource("BrandSecondaryBackground");

            if (_currentUser.RoleName == "Администратор")
                OpenEditWindow(orderId);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrderFormWindow.IsOpen)
            {
                MessageBox.Show("Уже открыто окно редактирования заказа.",
                                "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var w = new OrderFormWindow(null) { Owner = this };
            w.Closed += (_, __) => RefreshOrders();
            w.Show();
        }

        private void OpenEditWindow(int orderId)
        {
            if (OrderFormWindow.IsOpen)
            {
                MessageBox.Show("Уже открыто окно редактирования заказа.",
                                "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var w = new OrderFormWindow(orderId) { Owner = this };
            w.Closed += (_, __) => RefreshOrders();
            w.Show();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrderId == null)
            {
                MessageBox.Show("Выделите заказ кликом по карточке.",
                                "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var res = MessageBox.Show(
                "Удалить выбранный заказ?\nЭто действие необратимо.",
                "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;

            try
            {
                DbManager.DeleteOrder(_selectedOrderId.Value);
                _selectedOrderId = null;
                RefreshOrders();
                MessageBox.Show("Заказ удалён.",
                                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить заказ.\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
