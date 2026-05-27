using System;
using System.Windows;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.Windows
{
    public partial class OrderFormWindow : Window
    {
        public static bool IsOpen { get; private set; }

        private readonly int? _orderId;
        private readonly bool _isNew;

        public OrderFormWindow(int? orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            _isNew   = orderId == null;
            IsOpen   = true;
            Closed  += (_, __) => IsOpen = false;

            Title          = _isNew ? "Добавление заказа" : "Редактирование заказа";
            TitleText.Text = _isNew ? "Новый заказ"       : "Редактирование заказа";

            if (_isNew)
            {
                IdLabel.Visibility = Visibility.Collapsed;
                IdBox.Visibility   = Visibility.Collapsed;
            }

            

            LoadComboBoxes();
            if (!_isNew) LoadOrder(orderId!.Value);
        }

        private void LoadComboBoxes()
        {
            StatusBox.ItemsSource = DbManager.GetOrderStatuses();
            PickupBox.ItemsSource = DbManager.GetPickupPoints();
            ClientBox.ItemsSource = DbManager.GetClientUsers();
        }

        private void LoadOrder(int id)
        {
            var o = DbManager.GetOrderById(id);
            if (o == null)
            {
                MessageBox.Show("Заказ не найден.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            IdBox.Text           = o.OrderId.ToString();
            OrderDateBox.Text    = o.OrderDate;
            DeliveryDateBox.Text = o.DeliveryDate;
            CodeBox.Text         = o.PickupCode.ToString();

            foreach (var s in StatusBox.Items)
                if (s is OrderStatus st && st.Name == o.StatusName)
                    { StatusBox.SelectedItem = s; break; }

            foreach (var p in PickupBox.Items)
                if (p is PickupPoint pp && pp.PickupId == o.PickupId)
                    { PickupBox.SelectedItem = p; break; }

            foreach (var c in ClientBox.Items)
                if (c is User cu && cu.UserId == o.ClientId)
                    { ClientBox.SelectedItem = c; break; }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (StatusBox.SelectedItem is not OrderStatus status)
            {
                MessageBox.Show("Выберите статус заказа.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (PickupBox.SelectedItem is not PickupPoint pickup)
            {
                MessageBox.Show("Выберите пункт выдачи.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (ClientBox.SelectedItem is not User client)
            {
                MessageBox.Show("Выберите клиента.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int code = 0;
            if (!string.IsNullOrWhiteSpace(CodeBox.Text)
                && !int.TryParse(CodeBox.Text.Trim(), out code))
            {
                MessageBox.Show("Код получения должен быть целым числом.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var order = new Order
                {
                    OrderId      = _orderId ?? 0,
                    OrderDate    = OrderDateBox.Text.Trim(),
                    DeliveryDate = DeliveryDateBox.Text.Trim(),
                    PickupId     = pickup.PickupId,
                    ClientId     = client.UserId,
                    PickupCode   = code,
                    StatusName   = status.Name,
                };

                if (_isNew)
                {
                    DbManager.InsertOrder(order);
                    MessageBox.Show("Заказ добавлен.", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    DbManager.UpdateOrder(order);
                    MessageBox.Show("Заказ обновлён.", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ.\n" + ex.Message,
                                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
