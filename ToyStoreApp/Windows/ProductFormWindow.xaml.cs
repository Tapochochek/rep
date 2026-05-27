using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.Windows
{

    public partial class ProductFormWindow : Window
    {
        public static bool IsOpen { get; private set; }

        private readonly int? _productId;
        private readonly bool _isNew;

        private string  _currentPhotoPath = "";
        private string? _newPhotoSource;

        public ProductFormWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            _isNew     = productId == null;

            IsOpen  = true;
            Closed += (_, __) => IsOpen = false;

            Title          = _isNew ? "Добавление товара"    : "Редактирование товара";
            TitleText.Text = _isNew ? "Новый товар"          : "Редактирование товара";

            if (_isNew)
            {
                IdLabel.Visibility = Visibility.Collapsed;
                IdBox.Visibility   = Visibility.Collapsed;
            }

            LoadComboBoxes();
            ShowPhoto(null);

            if (!_isNew) LoadProduct(productId!.Value);
        }

        private void LoadComboBoxes()
        {
            CategoryBox.ItemsSource     = DbManager.GetCategories();
            ManufacturerBox.ItemsSource = DbManager.GetManufacturers();
            SupplierBox.ItemsSource     = DbManager.GetSuppliers();
            // Unity — текст, UnitBox заполняем уникальными значениями из Tovar
            UnitBox.ItemsSource         = DbManager.GetUnits();
        }

        private void LoadProduct(int id)
        {
            var p = DbManager.GetProductById(id);
            if (p == null)
            {
                MessageBox.Show("Товар не найден.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            IdBox.Text          = p.ProductId.ToString();
            ArticleBox.Text     = p.Article;
            NameBox.Text        = p.Name;
            PriceBox.Text       = p.Price.ToString("F2", CultureInfo.InvariantCulture);
            DiscountBox.Text    = p.Discount.ToString();
            StockBox.Text       = p.Stock.ToString();
            DescriptionBox.Text = p.Description ?? "";

            SelectComboBoxItemById(CategoryBox,     p.CategoryId,     "CategoryId");
            SelectComboBoxItemById(ManufacturerBox, p.ManufacturerId,  "ManufacturerId");
            SelectComboBoxItemById(SupplierBox,     p.SupplierId,      "SupplierId");
            // Unit выбираем по тексту (UnitName), а не по Id
            SelectUnitByName(p.UnitName);

            _currentPhotoPath = p.PhotoPath ?? "";
            ShowPhoto(_currentPhotoPath);
        }

        private static void SelectComboBoxItemById(System.Windows.Controls.ComboBox cb,
                                                   int id, string propName)
        {
            foreach (var item in cb.Items)
            {
                var prop = item?.GetType().GetProperty(propName);
                if (prop != null && (int)(prop.GetValue(item) ?? 0) == id)
                {
                    cb.SelectedItem = item;
                    return;
                }
            }
        }

        private void SelectUnitByName(string unitName)
        {
            foreach (var item in UnitBox.Items)
                if (item is Unit u && u.Name == unitName)
                {
                    UnitBox.SelectedItem = item;
                    return;
                }
        }

        private void ShowPhoto(string? path)
        {
            try
            {
                string? full = null;
                if (!string.IsNullOrWhiteSpace(path))
                {
                    full = Path.IsPathRooted(path)
                        ? path
                        : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
                    if (!File.Exists(full))
                    {
                        var alt = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                            path.Replace("resources/", "Resources/")
                                .Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(alt)) full = alt;
                    }
                }
                if (full == null || !File.Exists(full))
                    full = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                        "Resources", "picture.png");

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource   = new Uri(full, UriKind.Absolute);
                bmp.EndInit();
                PhotoImage.Source = bmp;
            }
            catch { PhotoImage.Source = null; }
        }

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "Выберите изображение",
                Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Все файлы (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;
            _newPhotoSource = dlg.FileName;
            ShowPhoto(_newPhotoSource);
        }

        private string? SaveImage(string sourcePath, string article)
        {
            try
            {
                var uploadsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                              "Resources", "uploads");
                Directory.CreateDirectory(uploadsDir);

                var ext        = Path.GetExtension(sourcePath).ToLower();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") ext = ".png";

                var safeArticle = string.IsNullOrWhiteSpace(article) ? "noart" : article;
                var fileName    = $"prod_{safeArticle}{ext}";
                var destPath    = Path.Combine(uploadsDir, fileName);

                var src = new BitmapImage();
                src.BeginInit();
                src.CacheOption = BitmapCacheOption.OnLoad;
                src.UriSource   = new Uri(sourcePath, UriKind.Absolute);
                src.EndInit();

                double scaleX = 300.0 / src.PixelWidth;
                double scaleY = 200.0 / src.PixelHeight;
                double scale  = Math.Min(scaleX, scaleY);
                if (scale > 1) scale = 1;

                var resized = new TransformedBitmap(src,
                    new System.Windows.Media.ScaleTransform(scale, scale));

                BitmapEncoder enc = ext == ".png"
                    ? new PngBitmapEncoder()
                    : new JpegBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(resized));

                using var fs = new FileStream(destPath, FileMode.Create);
                enc.Save(fs);

                return Path.Combine("Resources", "uploads", fileName).Replace('\\', '/');
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить изображение.\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleBox.Text.Trim();
            if (string.IsNullOrEmpty(article))
            {
                MessageBox.Show("Введите артикул товара.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string name = NameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Введите наименование товара.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CategoryBox.SelectedItem is not Category cat)
            {
                MessageBox.Show("Выберите категорию.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (ManufacturerBox.SelectedItem is not Manufacturer man)
            {
                MessageBox.Show("Выберите производителя.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (SupplierBox.SelectedItem is not Supplier sup)
            {
                MessageBox.Show("Выберите поставщика.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (UnitBox.SelectedItem is not Unit unit)
            {
                MessageBox.Show("Выберите единицу измерения.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string priceText = PriceBox.Text.Trim().Replace(',', '.');
            if (!double.TryParse(priceText, NumberStyles.Float,
                                 CultureInfo.InvariantCulture, out double price) || price < 0)
            {
                MessageBox.Show("Цена должна быть положительным числом.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!int.TryParse(DiscountBox.Text.Trim(), out int discount)
                || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!int.TryParse(StockBox.Text.Trim(), out int stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе должно быть неотрицательным числом.",
                                "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string photoPath = _currentPhotoPath;
            if (!string.IsNullOrEmpty(_newPhotoSource))
            {
                var saved = SaveImage(_newPhotoSource, article);
                if (saved != null)
                {
                    if (!string.IsNullOrEmpty(photoPath) && photoPath.Contains("uploads")
                        && photoPath != saved)
                    {
                        var oldFull = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, photoPath);
                        try { if (File.Exists(oldFull)) File.Delete(oldFull); } catch { }
                    }
                    photoPath = saved;
                }
            }

            try
            {
                var product = new Product
                {
                    ProductId      = _productId ?? 0,
                    Article        = article,
                    Name           = name,
                    UnitName       = unit.Name,       // строка, не Id
                    Price          = price,
                    SupplierId     = sup.SupplierId,
                    ManufacturerId = man.ManufacturerId,
                    CategoryId     = cat.CategoryId,
                    Discount       = discount,
                    Stock          = stock,
                    Description    = DescriptionBox.Text.Trim(),
                    PhotoPath      = photoPath ?? "",
                };

                if (_isNew)
                {
                    DbManager.InsertProduct(product);
                    MessageBox.Show("Товар успешно добавлен!", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    DbManager.UpdateProduct(product);
                    MessageBox.Show("Изменения сохранены.", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар.\n" + ex.Message,
                                "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
