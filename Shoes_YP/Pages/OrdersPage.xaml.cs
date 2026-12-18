using Shoes_YP.Windows;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Shoes_YP.Pages
{
    public partial class OrdersPage : Page
    {
        private List<OrderItem> _allOrders = new List<OrderItem>();
        private bool _isAdministrator;

        public OrdersPage()
        {
            InitializeComponent();
            _isAdministrator = Core.CurrentRole == "Администратор";
            AddOrderButton.Visibility = _isAdministrator ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                _allOrders = Core.Context.Order
                    .Include("PickupPoint")
                    .Include("OrderStatus")
                    .Include("User")
                    .ToList()
                    .Select(order => new OrderItem
                    {
                        OrderID = order.OrderID,
                        Code = "Код: " + order.PickupCode.ToString("0"),
                        Status = "Статус заказа: " + (order.OrderStatus == null ? "Не указан" : order.OrderStatus.StatusName),
                        Address = "Пункт выдачи: " + (order.PickupPoint == null ? "Не указан" : order.PickupPoint.PostalCode + ", " + order.PickupPoint.Address),
                        Customer = "Покупатель: " + (order.User == null ? "Не указан" : order.User.FullName),
                        OrderDate = "Дата заказа: " + (string.IsNullOrWhiteSpace(order.OrderDate) ? "Не указана" : order.OrderDate),
                        DeliveryDate = "Дата доставки:\n" + (string.IsNullOrWhiteSpace(order.DeliveryDate) ? "Не указана" : order.DeliveryDate),
                        IsEditable = _isAdministrator
                    })
                    .OrderBy(order => order.OrderID).ToList();

                OrdersList.ItemsSource = _allOrders;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список заказов.\n" + ex.Message, "Ошибка загрузки заказов", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdministrator) return;
            try
            {
                OrderEditWindow window = new OrderEditWindow(null);
                window.Owner = Window.GetWindow(this);
                if (window.ShowDialog() == true) LoadOrders();
            }
            catch (Exception ex) { MessageBox.Show("Не удалось открыть форму добавления заказа.\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void OrderCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isAdministrator) return;
            try
            {
                Border border = sender as Border;
                if (border == null) return;
                OrderItem card = border.DataContext as OrderItem;
                if (card == null) return;

                OrderEditWindow window = new OrderEditWindow(card.OrderID);
                window.Owner = Window.GetWindow(this);
                if (window.ShowDialog() == true) LoadOrders();
            }
            catch (Exception ex) { MessageBox.Show("Не удалось открыть заказ.\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null && NavigationService.CanGoBack) NavigationService.GoBack();
        }
    }

    public class OrderItem
    {
        public int OrderID { get; set; }
        public string Code { get; set; }
        public string Status { get; set; }
        public string Address { get; set; }
        public string Customer { get; set; }
        public string OrderDate { get; set; }
        public string DeliveryDate { get; set; }
        public bool IsEditable { get; set; }
    }
}