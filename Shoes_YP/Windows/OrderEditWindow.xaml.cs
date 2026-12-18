using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace Shoes_YP.Windows
{
    public partial class OrderEditWindow : Window
    {
        private readonly bool _isNew;
        private Order _order;
        private readonly CultureInfo _culture = CultureInfo.GetCultureInfo("ru-RU");

        public OrderEditWindow(int? orderId)
        {
            InitializeComponent();
            _isNew = !orderId.HasValue;

            try
            {
                LoadDirectories();

                if (_isNew)
                {
                    _order = new Order();
                    WindowTitle.Text = "Добавление заказа";
                    Title = "Добавление заказа";
                    OrderDatePicker.SelectedDate = DateTime.Today;
                    DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(14);
                    DeleteButton.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _order = Core.Context.Order.FirstOrDefault(item => item.OrderID == orderId.Value);
                    if (_order == null)
                    {
                        MessageBox.Show("Заказ не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        Close();
                        return;
                    }

                    WindowTitle.Text = "Редактирование заказа";
                    Title = "Редактирование заказа";
                    PickupCodeTextBox.Text = _order.PickupCode.ToString("0");
                    StatusComboBox.SelectedValue = _order.StatusID;

                    PickupPoint existingPoint = Core.Context.PickupPoint.FirstOrDefault(item => item.PickupPointID == _order.PickupPointID);
                    if (existingPoint != null) PickupPointTextBox.Text = existingPoint.PostalCode + ", " + existingPoint.Address;

                    if (!string.IsNullOrWhiteSpace(_order.OrderDate) && DateTime.TryParse(_order.OrderDate, _culture, DateTimeStyles.None, out DateTime orderDate))
                        OrderDatePicker.SelectedDate = orderDate;

                    if (!string.IsNullOrWhiteSpace(_order.DeliveryDate) && DateTime.TryParse(_order.DeliveryDate, _culture, DateTimeStyles.None, out DateTime deliveryDate))
                        DeliveryDatePicker.SelectedDate = deliveryDate;

                    DeleteButton.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть форму заказа.\n" + ex.Message, "Ошибка загрузки заказа", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void LoadDirectories()
        {
            StatusComboBox.ItemsSource = Core.Context.OrderStatus.OrderBy(item => item.StatusName).ToList();
        }

        private bool ValidateFields(out double pickupCode)
        {
            pickupCode = 0;
            if (string.IsNullOrWhiteSpace(PickupCodeTextBox.Text))
            {
                MessageBox.Show("Введите код получения заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                PickupCodeTextBox.Focus();
                return false;
            }

            bool codeIsValid = double.TryParse(PickupCodeTextBox.Text, NumberStyles.Any, _culture, out pickupCode) ||
                               double.TryParse(PickupCodeTextBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out pickupCode);

            if (!codeIsValid || pickupCode < 0)
            {
                MessageBox.Show("Код получения должен быть числом не меньше нуля.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                PickupCodeTextBox.Focus();
                return false;
            }

            if (StatusComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusComboBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(PickupPointTextBox.Text))
            {
                MessageBox.Show("Введите адрес пункта выдачи.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                PickupPointTextBox.Focus();
                return false;
            }

            if (!OrderDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                OrderDatePicker.Focus();
                return false;
            }

            if (!DeliveryDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату доставки.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                DeliveryDatePicker.Focus();
                return false;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                DeliveryDatePicker.Focus();
                return false;
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double pickupCode;
                if (!ValidateFields(out pickupCode)) return;

                _order.PickupCode = pickupCode;
                _order.StatusID = (int)StatusComboBox.SelectedValue;

                string addressText = PickupPointTextBox.Text.Trim();
                PickupPoint selectedPoint = Core.Context.PickupPoint.FirstOrDefault(item => (item.PostalCode + ", " + item.Address) == addressText);
                if (selectedPoint == null)
                {
                    string[] parts = addressText.Split(new[] { ',' }, 2);
                    string postalCode = parts.Length > 0 ? parts[0].Trim() : "";
                    string address = parts.Length > 1 ? parts[1].Trim() : addressText;
                    selectedPoint = new PickupPoint { PostalCode = postalCode, Address = address };
                    int maxPointId = Core.Context.PickupPoint.Any() ? Core.Context.PickupPoint.Max(p => p.PickupPointID) : 0;
                    selectedPoint.PickupPointID = maxPointId + 1;
                    Core.Context.PickupPoint.Add(selectedPoint);
                    Core.Context.SaveChanges();
                }
                _order.PickupPointID = selectedPoint.PickupPointID;

                _order.OrderDate = OrderDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd");
                _order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd");

                if (_isNew)
                {
                    if (Core.CurrentUser == null)
                    {
                        MessageBox.Show("Не удалось определить текущего пользователя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    _order.UserID = Core.CurrentUser.UserID;
                    int maxId = Core.Context.Order.Any() ? Core.Context.Order.Max(o => o.OrderID) : 0;
                    _order.OrderID = maxId + 1;
                    Core.Context.Order.Add(_order);
                }

                Core.Context.SaveChanges();
                MessageBox.Show(_isNew ? "Заказ успешно добавлен." : "Изменения заказа успешно сохранены.", "Сохранение заказа", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ.\n" + ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Вы действительно хотите удалить этот заказ? Связанные позиции заказа также будут удалены.", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                var orderProducts = Core.Context.OrderProduct.Where(item => item.OrderID == _order.OrderID).ToList();
                foreach (var op in orderProducts) Core.Context.OrderProduct.Remove(op);
                Core.Context.Order.Remove(_order);
                Core.Context.SaveChanges();

                MessageBox.Show("Заказ успешно удалён.", "Удаление заказа", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить заказ.\n" + ex.Message, "Ошибка удаления заказа", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}