using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using UP01._04.Models;

namespace UP01._04
{
    public partial class TovarEditWindow : Window
    {
        public static TovarEditWindow? Opened;

        private readonly int? tovarId;
        private readonly TovaryWindow listWindow;
        private string? oldPhoto;
        private string? newPhotoPath;

        public TovarEditWindow(int? id, TovaryWindow list)
        {
            InitializeComponent();
            tovarId = id;
            listWindow = list;
            Opened = this;
            Closed += Window_Closed;
            PrepareForm();
            LoadLists();
            LoadTovar();
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            Opened = null;
        }

        private void PrepareForm()
        {
            if (tovarId == null)
            {
                Title = "Добавление товара";
                HeaderText.Text = "Добавление товара";
                IdLabel.Visibility = Visibility.Collapsed;
                IdBox.Visibility = Visibility.Collapsed;
                DeleteButton.Visibility = Visibility.Collapsed;
                CountBox.Text = "0";
                SaleBox.Text = "0";
            }
            else
            {
                Title = "Редактирование товара";
                HeaderText.Text = "Редактирование товара";
                IdBox.Text = tovarId.Value.ToString();
            }

            PhotoImage.Source = LoadPhoto(null);
        }

        private void LoadLists()
        {
            try
            {
                ShopShoesContext db = new ShopShoesContext();
                CategoryBox.ItemsSource = db.Categories.OrderBy(item => item.Name).ToList();
                ManufactureBox.ItemsSource = db.Manufactures.OrderBy(item => item.Name).ToList();
                SupplierBox.ItemsSource = db.Suppliers.OrderBy(item => item.Name).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить списки для формы. Проверьте подключение к базе ShopShoes. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTovar()
        {
            if (tovarId == null)
            {
                return;
            }

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                Tovar? tovar = db.Tovars.Include(item => item.ProductStocks).FirstOrDefault(item => item.Id == tovarId.Value);
                if (tovar == null)
                {
                    MessageBox.Show("Товар не найден. Вернитесь назад и обновите список.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                NameBox.Text = tovar.Name;
                DescriptionBox.Text = tovar.Description;
                PriceBox.Text = tovar.Price.ToString("0.00");
                UnitBox.Text = tovar.EdinizaIzmerenia;
                SaleBox.Text = tovar.Sale.ToString("0.##");
                foreach (Category category in CategoryBox.Items)
                {
                    if (category.Id == tovar.Idcateogry)
                    {
                        CategoryBox.SelectedItem = category;
                    }
                }

                foreach (Manufacture manufacture in ManufactureBox.Items)
                {
                    if (manufacture.Id == tovar.Idmanufacture)
                    {
                        ManufactureBox.SelectedItem = manufacture;
                    }
                }

                foreach (Supplier supplier in SupplierBox.Items)
                {
                    if (supplier.Id == tovar.Idsupplier)
                    {
                        SupplierBox.SelectedItem = supplier;
                    }
                }
                oldPhoto = tovar.Photo;
                PhotoImage.Source = LoadPhoto(tovar.Photo);

                int count = 0;
                foreach (ProductStock stock in tovar.ProductStocks)
                {
                    count = count + stock.Stock;
                }

                CountBox.Text = count.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть товар. Проверьте подключение к базе и нажмите «Назад». Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PhotoButton_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp";
            dialog.Title = "Выбор фото товара";
            bool? ok = dialog.ShowDialog();
            if (ok != true)
            {
                return;
            }

            if (IsPhotoSizeOk(dialog.FileName) == false)
            {
                return;
            }

            newPhotoPath = dialog.FileName;
            try
            {
                PhotoImage.Source = LoadPhoto(newPhotoPath);
            }
            catch (Exception ex)
            {
                newPhotoPath = null;
                MessageBox.Show("Не удалось показать выбранный файл. Выберите другой JPG или PNG. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsPhotoSizeOk(string path)
        {
            try
            {
                FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read);
                BitmapDecoder decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                int width = decoder.Frames[0].PixelWidth;
                int height = decoder.Frames[0].PixelHeight;
                stream.Close();

                if (width > 300 || height > 200)
                {
                    MessageBox.Show("Фото слишком большое: " + width + "×" + height + " пикселей. Нужно не больше 300×200. Уменьшите картинку и выберите её снова.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                MessageBox.Show("Файл не удалось прочитать как изображение. Выберите файл JPG или PNG.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            string description = DescriptionBox.Text.Trim();
            string unit = UnitBox.Text.Trim();

            if (name == "")
            {
                MessageBox.Show("Введите наименование товара. Пустое название сохранить нельзя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (description == "")
            {
                MessageBox.Show("Введите описание товара. Пустое описание сохранить нельзя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (unit == "")
            {
                MessageBox.Show("Введите единицу измерения, например шт.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (CategoryBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите категорию из выпадающего списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (ManufactureBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите производителя из выпадающего списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (SupplierBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите поставщика из выпадающего списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (TryReadDecimal(PriceBox.Text, out decimal price) == false)
            {
                MessageBox.Show("Цена должна быть числом и может содержать сотые доли. Пример: 1990,50. Буквы и пустое поле не подходят.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (price < 0)
            {
                MessageBox.Show("Цена не может быть отрицательной. Введите число от 0, например 1990 или 1990,50.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (int.TryParse(CountBox.Text.Trim(), out int count) == false || count < 0)
            {
                MessageBox.Show("Количество на складе — целое число от 0 и больше. Дробные и отрицательные значения нельзя. Пример: 5.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (TryReadDecimal(SaleBox.Text, out decimal sale) == false || sale < 0 || sale > 100)
            {
                MessageBox.Show("Скидка задаётся в процентах от 0 до 100. Например: 10 или 15,5. Исправьте поле «Скидка».", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Category category = (Category)CategoryBox.SelectedItem;
            Manufacture manufacture = (Manufacture)ManufactureBox.SelectedItem;
            Supplier supplier = (Supplier)SupplierBox.SelectedItem;
            string? createdPhoto = null;

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                Tovar tovar;

                if (tovarId == null)
                {
                    int newId = 1;
                    if (db.Tovars.Any())
                    {
                        newId = db.Tovars.Max(item => item.Id) + 1;
                    }

                    tovar = new Tovar();
                    tovar.Id = newId;
                    // В форме артикула нет, а в базе поле обязательное.
                    tovar.Articul = "T" + newId;
                    db.Tovars.Add(tovar);
                }
                else
                {
                    Tovar? found = db.Tovars.FirstOrDefault(item => item.Id == tovarId.Value);
                    if (found == null)
                    {
                        MessageBox.Show("Товар уже удалён. Нажмите «Назад» и откройте список снова.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    tovar = found;
                }

                tovar.Name = name;
                tovar.Description = description;
                tovar.EdinizaIzmerenia = unit;
                tovar.Price = price;
                tovar.Sale = sale;
                tovar.Idcateogry = category.Id;
                tovar.Idmanufacture = manufacture.Id;
                tovar.Idsupplier = supplier.Id;

                if (newPhotoPath != null)
                {
                    createdPhoto = PhotoFiles.Copy(newPhotoPath, tovar.Id);
                    tovar.Photo = createdPhoto;
                }

                SaveStock(db, tovar, count);
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                PhotoFiles.DeleteOld(createdPhoto);
                MessageBox.Show("Не удалось сохранить товар. Проверьте данные и подключение к базе, затем нажмите «Сохранить» ещё раз. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (createdPhoto != null)
            {
                try
                {
                    PhotoFiles.DeleteOld(oldPhoto);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Данные сохранены, но старый файл фото удалить не удалось: " + ex.Message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            listWindow.LoadTovars();
            MessageBox.Show("Товар сохранён. Список товаров уже обновлён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }

        // В форме одно число, поэтому новый остаток записываем в первую строку склада.
        // Если число не меняли, размеры на складе не трогаем.
        private void SaveStock(ShopShoesContext db, Tovar tovar, int count)
        {
            List<ProductStock> stocks = db.ProductStocks.Where(item => item.Idtovar == tovar.Id).OrderBy(item => item.Id).ToList();
            if (stocks.Count == 0)
            {
                // Size без var путается с размером окна WPF.
                var size = db.Sizes.OrderBy(item => item.Id).FirstOrDefault();
                if (size == null)
                {
                    throw new Exception("В базе нет ни одного размера, количество записать некуда.");
                }

                int stockId = 1;
                if (db.ProductStocks.Any())
                {
                    stockId = db.ProductStocks.Max(item => item.Id) + 1;
                }

                ProductStock stock = new ProductStock();
                stock.Id = stockId;
                stock.Idtovar = tovar.Id;
                stock.IdtovarNavigation = tovar;
                stock.Idsizes = size.Id;
                stock.Stock = count;
                db.ProductStocks.Add(stock);
                return;
            }

            int oldCount = 0;
            foreach (ProductStock stock in stocks)
            {
                oldCount = oldCount + stock.Stock;
            }

            if (oldCount == count)
            {
                return;
            }

            stocks[0].Stock = count;
            int index = 1;
            while (index < stocks.Count)
            {
                stocks[index].Stock = 0;
                index = index + 1;
            }
        }

        private BitmapImage LoadPhoto(string? photo)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(PhotoFiles.Find(photo));
            image.EndInit();
            image.Freeze();
            return image;
        }

        // Запятая и точка оба принимаются: 1990,50 и 1990.50.
        private bool TryReadDecimal(string text, out decimal number)
        {
            string normal = text.Trim().Replace(",", ".");
            return decimal.TryParse(normal, NumberStyles.Number, CultureInfo.InvariantCulture, out number);
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (tovarId == null)
            {
                return;
            }

            bool deleted = listWindow.DeleteTovar(tovarId.Value);
            if (deleted)
            {
                this.Close();
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
