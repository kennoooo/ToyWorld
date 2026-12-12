using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace ToyWorld
{
    public partial class ProductEditWindow : Window
    {
        /// <summary>Признак открытого окна редактирования: второе окно открыть нельзя.</summary>
        public static bool IsOpened { get; private set; }

        private readonly Products editedProduct;
        private readonly bool isNew;
        private string newPhotoSourcePath;

        public ProductEditWindow(Products product)
        {
            InitializeComponent();
            IsOpened = true;
            editedProduct = product;
            isNew = product == null;

            LoadLists();
            if (isNew)
            {
                Title = "Добавление товара — ООО «МирИгрушек»";
                HeaderTextBlock.Text = "Добавление нового товара";
                // ID при добавлении не отображается, он вычисляется автоматически
                IdLabel.Visibility = Visibility.Collapsed;
                IdTextBox.Visibility = Visibility.Collapsed;
                PhotoImage.Source = ImageHelper.LoadPlaceholder();
            }
            else
            {
                Title = "Редактирование товара — ООО «МирИгрушек»";
                HeaderTextBlock.Text = "Редактирование товара";
                FillFields();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            IsOpened = false;
            base.OnClosed(e);
        }

        private void LoadLists()
        {
            CategoryComboBox.ItemsSource = Core.DB.Categories.OrderBy(c => c.CategoryName).ToList();
            SupplierComboBox.ItemsSource = Core.DB.Suppliers.OrderBy(s => s.SupplierName).ToList();
        }

        /// <summary>Подгружает в поля формы данные выбранного товара из БД.</summary>
        private void FillFields()
        {
            IdTextBox.Text = editedProduct.ProductId.ToString();
            ArticleTextBox.Text = editedProduct.Article;
            NameTextBox.Text = editedProduct.ProductName;
            CategoryComboBox.SelectedItem = editedProduct.Categories;
            DescriptionTextBox.Text = editedProduct.Description;
            ManufacturerTextBox.Text = editedProduct.Manufacturers.ManufacturerName;
            SupplierComboBox.SelectedItem = editedProduct.Suppliers;
            PriceTextBox.Text = editedProduct.Price.ToString("0.00");
            UnitTextBox.Text = editedProduct.Units.UnitName;
            QuantityTextBox.Text = editedProduct.Quantity.ToString();
            DiscountTextBox.Text = editedProduct.Discount.ToString("0.##");
            PhotoImage.Source = ImageHelper.Load(editedProduct.Photo);
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите фото товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                PhotoImage.Source = ImageHelper.LoadFromFile(dialog.FileName);
                newPhotoSourcePath = dialog.FileName;
            }
            catch (Exception)
            {
                UserMessages.Error("Не удалось открыть выбранный файл как изображение.\nВыберите файл формата JPG, PNG или BMP.",
                    "Ошибка загрузки фото");
            }
        }

        private static bool TryParseDecimal(string text, out decimal value)
        {
            text = text.Trim().Replace(" ", string.Empty).Replace('.', ',');
            return decimal.TryParse(text, NumberStyles.Number, new CultureInfo("ru-RU"), out value);
        }

        /// <summary>Проверяет все поля формы и сохраняет товар в БД.</summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            List<string> errors = new List<string>();

            string article = ArticleTextBox.Text.Trim();
            if (article == string.Empty)
            {
                errors.Add("• Введите артикул товара.");
            }

            string name = NameTextBox.Text.Trim();
            if (name == string.Empty)
            {
                errors.Add("• Введите наименование товара.");
            }

            if (CategoryComboBox.SelectedItem == null)
            {
                errors.Add("• Выберите категорию товара из списка.");
            }

            string manufacturerName = ManufacturerTextBox.Text.Trim();
            if (manufacturerName == string.Empty)
            {
                errors.Add("• Введите производителя.");
            }
            if (SupplierComboBox.SelectedItem == null)
            {
                errors.Add("• Выберите поставщика из списка.");
            }

            string unitName = UnitTextBox.Text.Trim();
            if (unitName == string.Empty)
            {
                errors.Add("• Введите единицу измерения (например, шт.).");
            }

            decimal price;
            if (!TryParseDecimal(PriceTextBox.Text, out price))
            {
                errors.Add("• Цена должна быть числом, например 1250,50.");
            }
            else if (price < 0)
            {
                errors.Add("• Цена не может быть отрицательной.");
            }
            else if (Math.Round(price, 2) != price)
            {
                errors.Add("• В цене допускается не более двух знаков после запятой (копейки).");
            }

            int quantity;
            if (!int.TryParse(QuantityTextBox.Text.Trim(), out quantity))
            {
                errors.Add("• Количество на складе должно быть целым числом.");
            }
            else if (quantity < 0)
            {
                errors.Add("• Количество на складе не может быть отрицательным.");
            }

            decimal discount;
            if (!TryParseDecimal(DiscountTextBox.Text, out discount))
            {
                errors.Add("• Скидка должна быть числом от 0 до 100.");
            }
            else if (discount < 0 || discount > 100 || Math.Round(discount, 2) != discount)
            {
                errors.Add("• Скидка должна быть от 0 до 100 процентов (не более двух знаков после запятой).");
            }

            if (errors.Count == 0 && article != string.Empty)
            {
                int currentId = isNew ? 0 : editedProduct.ProductId;
                if (Core.DB.Products.Any(p => p.Article == article && p.ProductId != currentId))
                {
                    errors.Add("• Товар с артикулом «" + article + "» уже есть в базе. Укажите другой артикул.");
                }
            }

            if (errors.Count > 0)
            {
                UserMessages.Error("Товар не сохранён. Исправьте ошибки:\n\n" + string.Join("\n", errors), "Ошибка ввода данных");
                return;
            }

            string savedPhoto = null;
            Products product = isNew ? new Products() : editedProduct;
            try
            {
                string oldPhoto = product.Photo;
                Categories category = (Categories)CategoryComboBox.SelectedItem;
                Manufacturers manufacturer = GetOrCreateManufacturer(ManufacturerTextBox.Text.Trim());
                Suppliers supplier = (Suppliers)SupplierComboBox.SelectedItem;
                Units unit = GetOrCreateUnit(unitName);

                product.Article = article;
                product.ProductName = name;
                product.Categories = category;
                product.Manufacturers = manufacturer;
                product.Suppliers = supplier;
                product.Units = unit;
                product.Price = price;
                product.Quantity = quantity;
                product.Discount = discount;
                product.Description = DescriptionTextBox.Text.Trim() == string.Empty ? null : DescriptionTextBox.Text.Trim();

                if (newPhotoSourcePath != null)
                {
                    savedPhoto = ImageHelper.SaveResized(newPhotoSourcePath, article);
                    product.Photo = savedPhoto;
                }

                if (isNew)
                {
                    product.ProductId = DbHelper.NextProductId();
                    Core.DB.Products.Add(product);
                }

                Core.DB.SaveChanges();

                // при замене фото старый файл удаляется из папки приложения
                if (savedPhoto != null)
                {
                    DbHelper.DeletePhotoIfUnused(oldPhoto, product.ProductId);
                }

                UserMessages.Info(isNew ? "Товар успешно добавлен." : "Изменения товара сохранены.", "Сохранение выполнено");
                DialogResult = true;
            }
            catch (Exception ex)
            {
                DbHelper.DiscardChanges();
                ImageHelper.DeleteFile(savedPhoto);
                UserMessages.Error("Не удалось сохранить товар в базе данных.\n\n" + ex.Message, "Ошибка сохранения");
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        /// <summary>Единица измерения по названию; если такой ещё нет в справочнике — создаётся.</summary>
        private static Units GetOrCreateUnit(string name)
        {
            Units unit = Core.DB.Units.FirstOrDefault(u => u.UnitName == name);
            if (unit == null)
            {
                unit = new Units { UnitName = name };
                Core.DB.Units.Add(unit);
            }

            return unit;
        }

        /// <summary>Производитель по названию; если его ещё нет в справочнике — создаётся новый.</summary>
        private static Manufacturers GetOrCreateManufacturer(string name)
        {
            Manufacturers manufacturer = Core.DB.Manufacturers.FirstOrDefault(m => m.ManufacturerName == name);
            if (manufacturer == null)
            {
                manufacturer = new Manufacturers { ManufacturerName = name };
                Core.DB.Manufacturers.Add(manufacturer);
            }

            return manufacturer;
        }
    }
}
