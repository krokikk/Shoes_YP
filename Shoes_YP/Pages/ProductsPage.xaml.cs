using Shoes_YP.Windows;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shoes_YP.Pages
{
    public partial class ProductsPage : Page
    {
        private List<ProductItem> _allProducts = new List<ProductItem>();
        private bool _isInitializing;
        private bool IsAdministrator => Core.CurrentRole == "Администратор";

        public ProductsPage()
        {
            InitializeComponent();
            ConfigureAccess();
            LoadData();
            FIOTB.Text = Core.CurrentUser != null ? Core.CurrentUser.FullName : "";
        }

        private void ConfigureAccess()
        {
            bool canUseFilters = Core.CurrentRole == "Менеджер" || Core.CurrentRole == "Администратор";
            FilterPanel.Visibility = canUseFilters ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = canUseFilters ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            BackButton.Visibility = NavigationService != null && NavigationService.CanGoBack ? Visibility.Visible : Visibility.Collapsed;

            if (!canUseFilters) return;

            _isInitializing = true;
            SupplierComboBox.Items.Add("Все поставщики");
            SortComboBox.Items.Add("Без сортировки");
            SortComboBox.Items.Add("Количество по возрастанию");
            SortComboBox.Items.Add("Количество по убыванию");
            SupplierComboBox.SelectedIndex = 0;
            SortComboBox.SelectedIndex = 0;
            _isInitializing = false;
        }

        private void LoadData()
        {
            try
            {
                List<Product> products = Core.Context.Product
                    .Include("Category")
                    .Include("Manufacturer")
                    .Include("Supplier")
                    .Include("ProductName")
                    .ToList();

                // остатки считаем одним запросом, чтобы не делать по запросу на каждый товар
                Dictionary<int, double> stockByProduct = Core.Context.ProductStock
                    .GroupBy(ps => ps.ProductID)
                    .ToDictionary(g => g.Key, g => g.Sum(ps => (double?)ps.QuantityInStock) ?? 0);

                _allProducts = products.Select(product =>
                {
                    double discount = product.Discount;
                    double price = product.Price;
                    double quantity = stockByProduct.ContainsKey(product.ProductID) ? stockByProduct[product.ProductID] : 0;
                    double discountedPrice = price * (1 - discount / 100);
                    bool hasDiscount = discount > 0;
                    bool isOutOfStock = quantity == 0;

                    Brush cardBackground = Brushes.White;
                    if (isOutOfStock)
                    {
                        cardBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ADD8E6"));
                    }
                    else if (discount > 15)
                    {
                        cardBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"));
                    }

                    return new ProductItem
                    {
                        ProductID = product.ProductID,
                        Article = product.Article,
                        Name = product.ProductName == null ? "" : product.ProductName.Name,
                        Category = product.Category == null ? "" : product.Category.CategoryName,
                        Description = product.Description,
                        Maker = product.Manufacturer == null ? "" : product.Manufacturer.ManufacturerName,
                        Supplier = product.Supplier == null ? "" : product.Supplier.SupplierName,
                        Unit = product.Unit,
                        UnitPrice = price.ToString("0.##") + " ₽",
                        Quantity = "На складе: " + quantity.ToString("0.##") + " " + product.Unit,
                        DiscountText = hasDiscount ? "Скидка: " + discount.ToString("0.##") + "%" : "",
                        OldPrice = price.ToString("0.##") + " ₽",
                        NewPrice = discountedPrice.ToString("0.##") + " ₽",
                        OldPriceVisibility = hasDiscount ? Visibility.Visible : Visibility.Collapsed,
                        CardBackground = cardBackground,
                        Photo = LoadProductPhoto(product.Photo),
                        PriceValue = price,
                        QuantityValue = quantity,
                        IsEditable = IsAdministrator
                    };
                }).ToList();

                if (FilterPanel.Visibility == Visibility.Visible)
                {
                    _isInitializing = true;
                    SupplierComboBox.Items.Clear();
                    SupplierComboBox.Items.Add("Все поставщики");
                    List<string> suppliers = _allProducts
                        .Select(product => product.Supplier)
                        .Where(supplier => !string.IsNullOrWhiteSpace(supplier))
                        .Distinct()
                        .OrderBy(supplier => supplier)
                        .ToList();
                    foreach (string supplier in suppliers)
                    {
                        SupplierComboBox.Items.Add(supplier);
                    }
                    SupplierComboBox.SelectedIndex = 0;
                    _isInitializing = false;
                }

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список товаров.\n" + ex.Message, "Ошибка загрузки товаров", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            try
            {
                IEnumerable<ProductItem> filteredProducts = _allProducts;

                if (FilterPanel.Visibility == Visibility.Visible)
                {
                    string searchText = SearchTextBox.Text.Trim();
                    if (!string.IsNullOrWhiteSpace(searchText))
                    {
                        filteredProducts = filteredProducts.Where(product =>
                            ContainsText(product.Article, searchText) ||
                            ContainsText(product.Name, searchText) ||
                            ContainsText(product.Category, searchText) ||
                            ContainsText(product.Maker, searchText) ||
                            ContainsText(product.Supplier, searchText) ||
                            ContainsText(product.Unit, searchText) ||
                            ContainsText(product.Description, searchText));
                    }

                    string selectedSupplier = SupplierComboBox.SelectedItem as string;
                    if (!string.IsNullOrWhiteSpace(selectedSupplier) && selectedSupplier != "Все поставщики")
                    {
                        filteredProducts = filteredProducts.Where(product => product.Supplier == selectedSupplier);
                    }

                    string selectedSort = SortComboBox.SelectedItem as string;
                    switch (selectedSort)
                    {
                        case "Количество по возрастанию": filteredProducts = filteredProducts.OrderBy(p => p.QuantityValue); break;
                        case "Количество по убыванию": filteredProducts = filteredProducts.OrderByDescending(p => p.QuantityValue); break;
                    }
                }

                ProductsListBox.ItemsSource = filteredProducts.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось обновить список товаров.\n" + ex.Message, "Ошибка отображения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ContainsText(string source, string searchText)
        {
            return !string.IsNullOrEmpty(source) && source.IndexOf(searchText, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private ImageSource LoadProductPhoto(string photoPath)
        {
            string fileName = Path.GetFileName(photoPath ?? "");
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                try
                {
                    Uri resourceUri = new Uri("pack://application:,,,/Resources/" + fileName, UriKind.Absolute);
                    BitmapImage resourceImage = new BitmapImage();
                    resourceImage.BeginInit();
                    resourceImage.UriSource = resourceUri;
                    resourceImage.CacheOption = BitmapCacheOption.OnLoad;
                    resourceImage.EndInit();
                    return resourceImage;
                }
                catch { }
            }

            try
            {
                BitmapImage defaultImage = new BitmapImage();
                defaultImage.BeginInit();
                defaultImage.UriSource = new Uri("pack://application:,,,/Resources/picture.png", UriKind.Absolute);
                defaultImage.CacheOption = BitmapCacheOption.OnLoad;
                defaultImage.EndInit();
                return defaultImage;
            }
            catch { return null; }
        }

        private void OpenEditWindow(int? productId)
        {
            if (Core.IsEditWindowOpen)
            {
                MessageBox.Show("Уже открыто окно редактирования товара. Закройте его, чтобы открыть новое.", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                ProductEditWindow window = new ProductEditWindow(productId);
                window.Owner = Window.GetWindow(this);
                window.Closed += (s, e) => Core.IsEditWindowOpen = false;
                Core.IsEditWindowOpen = true;
                if (window.ShowDialog() == true) LoadData();
            }
            catch (Exception ex)
            {
                Core.IsEditWindowOpen = false;
                MessageBox.Show("Не удалось открыть окно товара.\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdministrator) return;
            OpenEditWindow(null);
        }

        private void ProductsListBox_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!IsAdministrator) return;
            ProductItem product = ProductsListBox.SelectedItem as ProductItem;
            if (product == null) return;
            OpenEditWindow(product.ProductID);
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentRole != "Менеджер" && Core.CurrentRole != "Администратор") return;
            try { NavigationService.Navigate(new OrdersPage()); }
            catch (Exception ex) { MessageBox.Show("Не удалось открыть список заказов.\n" + ex.Message, "Ошибка навигации", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null && NavigationService.CanGoBack) NavigationService.GoBack();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) { if (!_isInitializing) ApplyFilters(); }
        private void SupplierComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (!_isInitializing) ApplyFilters(); }
        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (!_isInitializing) ApplyFilters(); }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Вы действительно хотите выйти из аккаунта?", "Подтверждение выхода", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                Core.Logout();
                try { NavigationService.Navigate(new LoginPage()); }
                catch (Exception ex) { MessageBox.Show("Не удалось выйти из приложения.\n" + ex.Message, "Ошибка навигации", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }
    }

    public class ProductItem
    {
        public int ProductID { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Maker { get; set; }
        public string Supplier { get; set; }
        public string Unit { get; set; }
        public string UnitPrice { get; set; }
        public string Quantity { get; set; }
        public string DiscountText { get; set; }
        public string OldPrice { get; set; }
        public string NewPrice { get; set; }
        public Visibility OldPriceVisibility { get; set; }
        public Brush CardBackground { get; set; }
        public ImageSource Photo { get; set; }
        public double PriceValue { get; set; }
        public double QuantityValue { get; set; }
        public bool IsEditable { get; set; }
    }
}