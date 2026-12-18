using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Shoes_YP.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly Product _product;
        private readonly bool _isNew;
        private string _selectedPhotoPath;
        private string _oldPhotoPath;
        private readonly CultureInfo _culture = CultureInfo.GetCultureInfo("ru-RU");

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _isNew = !productId.HasValue;

            try
            {
                LoadDirectories();
                CategoryComboBox.ItemsSource = Core.Context.Category.OrderBy(item => item.CategoryName).ToList();
                ManufacturerComboBox.ItemsSource = Core.Context.Manufacturer.OrderBy(item => item.ManufacturerName).ToList();
                SupplierComboBox.ItemsSource = Core.Context.Supplier.OrderBy(item => item.SupplierName).ToList();

                if (_isNew)
                {
                    _product = new Product { Price = 0, Discount = 0 };
                    WindowTitleTextBlock.Text = "Добавление товара";
                    DeleteButton.Visibility = Visibility.Collapsed;
                    IdTextBox.Visibility = Visibility.Collapsed;
                    ShowDefaultPhoto();
                }
                else
                {
                    _product = Core.Context.Product.FirstOrDefault(item => item.ProductID == productId.Value);
                    if (_product == null)
                    {
                        MessageBox.Show("Товар не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        Close();
                        return;
                    }

                    WindowTitleTextBlock.Text = "Редактирование товара";
                    DeleteButton.Visibility = Visibility.Visible;
                    IdTextBox.Visibility = Visibility.Visible;
                    IdTextBox.IsReadOnly = true;
                    LoadProductInformation();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные для редактирования товара.\n" + ex.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void LoadDirectories()
        {
            string photoDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductPhotos");
            if (!Directory.Exists(photoDirectory)) Directory.CreateDirectory(photoDirectory);
        }

        private void LoadProductInformation()
        {
            IdTextBox.Text = _product.ProductID.ToString();
            ArticleTextBox.Text = _product.Article;
            NameTextBox.Text = _product.ProductName != null ? _product.ProductName.Name : "";
            UnitTextBox.Text = _product.Unit;
            PriceTextBox.Text = _product.Price.ToString(_culture);
            DiscountTextBox.Text = _product.Discount.ToString(_culture);
            DescriptionTextBox.Text = _product.Description;

            CategoryComboBox.SelectedValue = _product.CategoryID;
            ManufacturerComboBox.SelectedValue = _product.ManufacturerID;
            SupplierComboBox.SelectedValue = _product.SupplierID;

            double totalQuantity = Core.Context.ProductStock
                .Where(ps => ps.ProductID == _product.ProductID)
                .Sum(ps => (double?)ps.QuantityInStock) ?? 0;
            QuantityTextBox.Text = totalQuantity.ToString(_culture);

            _oldPhotoPath = _product.Photo;
            LoadPhoto(_product.Photo);
        }

        private void LoadPhoto(string photoPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(photoPath)) { ShowDefaultPhoto(); return; }

                string fullPath = Path.IsPathRooted(photoPath) ? photoPath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, photoPath);
                if (File.Exists(fullPath))
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.UriSource = new Uri(fullPath, UriKind.Absolute);
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.EndInit();
                    ProductImage.Source = image;
                    return;
                }

                string fileName = Path.GetFileName(photoPath);
                Uri resourceUri = new Uri("pack://application:,,,/Resources/" + fileName, UriKind.Absolute);
                BitmapImage resourceImage = new BitmapImage();
                resourceImage.BeginInit();
                resourceImage.UriSource = resourceUri;
                resourceImage.CacheOption = BitmapCacheOption.OnLoad;
                resourceImage.EndInit();
                ProductImage.Source = resourceImage;
            }
            catch { ShowDefaultPhoto(); }
        }

        private void ShowDefaultPhoto()
        {
            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri("pack://application:,,,/Resources/picture.png", UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                ProductImage.Source = image;
            }
            catch { ProductImage.Source = null; }
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog dialog = new OpenFileDialog { Title = "Выбор фотографии товара", Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp", Multiselect = false };
                if (dialog.ShowDialog() == true)
                {
                    _selectedPhotoPath = dialog.FileName;
                    LoadPhoto(_selectedPhotoPath);
                }
            }
            catch (Exception ex) { MessageBox.Show("Не удалось выбрать фотографию.\n" + ex.Message, "Ошибка выбора фотографии", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private bool TryGetNumber(string value, out double result)
        {
            return double.TryParse(value, NumberStyles.Float, _culture, out result);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ArticleTextBox.Text) || string.IsNullOrWhiteSpace(NameTextBox.Text) || string.IsNullOrWhiteSpace(UnitTextBox.Text))
                {
                    MessageBox.Show("Заполните артикул, наименование и единицу измерения.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (CategoryComboBox.SelectedValue == null || ManufacturerComboBox.SelectedValue == null || SupplierComboBox.SelectedValue == null)
                {
                    MessageBox.Show("Выберите категорию, производителя и поставщика.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                double price, discount, quantity;
                if (!TryGetNumber(PriceTextBox.Text, out price) || !TryGetNumber(DiscountTextBox.Text, out discount) || !TryGetNumber(QuantityTextBox.Text, out quantity))
                {
                    MessageBox.Show("Цена, скидка и количество должны быть числами.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (price < 0 || discount < 0 || discount > 100 || quantity < 0)
                {
                    MessageBox.Show("Проверьте значения цены, скидки и количества. Они не могут быть отрицательными, скидка не может превышать 100%.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                ProductName productName = Core.Context.ProductName.FirstOrDefault(pn => pn.Name == NameTextBox.Text.Trim());
                if (productName == null)
                {
                    MessageBox.Show("Наименование товара должно соответствовать существующему типу (Ботинки, Туфли, Кроссовки, Полуботинки, Кеды, Тапочки, Сапоги).", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _product.Article = ArticleTextBox.Text.Trim();
                _product.ProductNameID = productName.NameID;
                _product.Unit = UnitTextBox.Text.Trim();
                _product.Description = DescriptionTextBox.Text.Trim();

                _product.CategoryID = (int)CategoryComboBox.SelectedValue;
                _product.ManufacturerID = (int)ManufacturerComboBox.SelectedValue;
                _product.SupplierID = (int)SupplierComboBox.SelectedValue;

                _product.Price = price;
                _product.Discount = discount;

                string newPhotoPath = null;
                if (!string.IsNullOrWhiteSpace(_selectedPhotoPath))
                {
                    string extension = Path.GetExtension(_selectedPhotoPath);
                    string fileName = Guid.NewGuid().ToString("N") + extension;
                    string photoDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductPhotos");
                    Directory.CreateDirectory(photoDirectory);
                    string destinationPath = Path.Combine(photoDirectory, fileName);
                    File.Copy(_selectedPhotoPath, destinationPath, false);
                    newPhotoPath = Path.Combine("ProductPhotos", fileName);
                }

                if (!string.IsNullOrWhiteSpace(newPhotoPath)) _product.Photo = newPhotoPath;

                if (_isNew)
                {
                    int maxId = Core.Context.Product.Any() ? Core.Context.Product.Max(p => p.ProductID) : 0;
                    _product.ProductID = maxId + 1;
                    Core.Context.Product.Add(_product);
                }

                UpdateProductStock((int)quantity);
                Core.Context.SaveChanges();
                if (!string.IsNullOrWhiteSpace(newPhotoPath)) DeleteOldPhoto();

                MessageBox.Show(_isNew ? "Товар успешно добавлен." : "Изменения успешно сохранены.", "Сохранение товара", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар.\n" + ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateProductStock(int newTotalQuantity)
        {
            var stockRecords = Core.Context.ProductStock.Where(ps => ps.ProductID == _product.ProductID).ToList();
            if (!stockRecords.Any()) return;

            double totalOld = stockRecords.Sum(ps => (double)ps.QuantityInStock);
            if (totalOld > 0)
            {
                foreach (var record in stockRecords)
                {
                    record.QuantityInStock = (int)Math.Round(record.QuantityInStock * newTotalQuantity / totalOld);
                }
            }
            else
            {
                int perSize = (int)Math.Floor((double)newTotalQuantity / stockRecords.Count);
                int remainder = newTotalQuantity - perSize * stockRecords.Count;
                for (int i = 0; i < stockRecords.Count; i++)
                {
                    stockRecords[i].QuantityInStock = perSize + (i < remainder ? 1 : 0);
                }
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool hasOrders = Core.Context.OrderProduct.Any(item => item.ProductID == _product.ProductID);
                if (hasOrders)
                {
                    MessageBox.Show("Нельзя удалить товар, который присутствует в заказах. Сначала удалите связанные заказы.", "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult result = MessageBox.Show("Вы действительно хотите удалить этот товар? Действие необратимо.", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes) return;

                Core.Context.Product.Remove(_product);
                Core.Context.SaveChanges();
                DeleteOldPhoto();

                MessageBox.Show("Товар успешно удалён.", "Удаление товара", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить товар.\n" + ex.Message, "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteOldPhoto()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_oldPhotoPath)) return;
                string fullPath = Path.IsPathRooted(_oldPhotoPath) ? _oldPhotoPath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _oldPhotoPath);
                string productPhotoDirectory = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductPhotos"));
                string fullPhotoPath = Path.GetFullPath(fullPath);
                if (fullPhotoPath.StartsWith(productPhotoDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPhotoPath))
                {
                    File.Delete(fullPhotoPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Данные товара сохранены, но старую фотографию удалить не удалось.\n" + ex.Message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}