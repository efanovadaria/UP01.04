using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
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

                foreach (var size in db.Sizes.OrderBy(item => item.Sizes).ToList())
                {
                    StackPanel row = new StackPanel();
                    row.Orientation = Orientation.Horizontal;
                    row.Margin = new Thickness(0, 4, 16, 4);

                    CheckBox box = new CheckBox();
                    box.Content = size.Sizes.ToString("0.#");
                    box.Tag = size.Id;
                    box.VerticalAlignment = VerticalAlignment.Center;
                    box.FontSize = 16;
                    box.Checked += SizeBox_Changed;
                    box.Unchecked += SizeBox_Changed;

                    TextBox countBox = new TextBox();
                    countBox.Width = 50;
                    countBox.Margin = new Thickness(6, 0, 0, 0);
                    countBox.Padding = new Thickness(4, 2, 4, 2);
                    countBox.Text = "0";
                    countBox.IsEnabled = false;
                    countBox.ToolTip = "Сколько штук размера " + box.Content + " на складе";

                    row.Children.Add(box);
                    row.Children.Add(countBox);
                    SizesPanel.Children.Add(row);
                }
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
                Tovar? tovar = db.Tovars.Include(item => item.ProductStocks).Include(item => item.Idsizes).FirstOrDefault(item => item.Id == tovarId.Value);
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

                foreach (StackPanel row in SizesPanel.Children)
                {
                    CheckBox box = (CheckBox)row.Children[0];
                    TextBox countBox = (TextBox)row.Children[1];
                    int sizeId = (int)box.Tag;
                    bool selected = false;
                    int count = 0;

                    foreach (var size in tovar.Idsizes)
                    {
                        if (size.Id == sizeId)
                        {
                            selected = true;
                        }
                    }

                    foreach (ProductStock stock in tovar.ProductStocks)
                    {
                        if (stock.Idsizes == sizeId)
                        {
                            selected = true;
                            count = count + stock.Stock;
                        }
                    }

                    box.IsChecked = selected;
                    countBox.Text = count.ToString();
                    countBox.IsEnabled = selected;
                }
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

            List<SizeCount>? selectedSizes = ReadSizeCounts();
            if (selectedSizes == null)
            {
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
                    Tovar? found = db.Tovars.Include(item => item.Idsizes).FirstOrDefault(item => item.Id == tovarId.Value);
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

                SaveSizes(db, tovar, selectedSizes);
                SaveStock(db, tovar, selectedSizes);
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

        private void SizeBox_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox box = (CheckBox)sender;
            StackPanel row = (StackPanel)box.Parent;
            TextBox countBox = (TextBox)row.Children[1];
            if (box.IsChecked == true)
            {
                countBox.IsEnabled = true;
            }
            else
            {
                countBox.IsEnabled = false;
            }
        }

        private List<SizeCount>? ReadSizeCounts()
        {
            List<SizeCount> result = new List<SizeCount>();
            foreach (StackPanel row in SizesPanel.Children)
            {
                CheckBox box = (CheckBox)row.Children[0];
                if (box.IsChecked != true)
                {
                    continue;
                }

                TextBox countBox = (TextBox)row.Children[1];
                bool ok = int.TryParse(countBox.Text.Trim(), out int count);
                if (ok == false || count < 0)
                {
                    MessageBox.Show("Для размера " + box.Content + " введите целое количество от 0. Пример: 5. Пустое поле и буквы не подходят.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                SizeCount item = new SizeCount();
                item.SizeId = (int)box.Tag;
                item.Count = count;
                result.Add(item);
            }

            if (result.Count == 0)
            {
                MessageBox.Show("Отметьте хотя бы один размер и укажите его количество. Без размера товар сохранить нельзя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }

            return result;
        }

        private void SaveSizes(ShopShoesContext db, Tovar tovar, List<SizeCount> selected)
        {
            tovar.Idsizes.Clear();
            foreach (SizeCount item in selected)
            {
                // Size без var путается с размером окна WPF.
                var size = db.Sizes.First(row => row.Id == item.SizeId);
                tovar.Idsizes.Add(size);
            }
        }

        // У каждого отмеченного размера своё количество. Снятый размер со склада убирается.
        private void SaveStock(ShopShoesContext db, Tovar tovar, List<SizeCount> selected)
        {
            List<ProductStock> stocks = db.ProductStocks.Where(item => item.Idtovar == tovar.Id).ToList();
            List<ProductStock> remove = new List<ProductStock>();
            foreach (ProductStock stock in stocks)
            {
                bool keep = false;
                foreach (SizeCount item in selected)
                {
                    if (item.SizeId == stock.Idsizes)
                    {
                        keep = true;
                    }
                }

                if (keep == false)
                {
                    remove.Add(stock);
                }
            }

            foreach (ProductStock stock in remove)
            {
                db.ProductStocks.Remove(stock);
                stocks.Remove(stock);
            }

            foreach (SizeCount item in selected)
            {
                ProductStock? found = null;
                foreach (ProductStock stock in stocks)
                {
                    if (stock.Idsizes != item.SizeId)
                    {
                        continue;
                    }

                    if (found == null)
                    {
                        found = stock;
                    }
                    else
                    {
                        remove.Add(stock);
                    }
                }

                if (found == null)
                {
                    ProductStock created = new ProductStock();
                    created.Id = NextStockId(db, stocks);
                    created.Idtovar = tovar.Id;
                    created.IdtovarNavigation = tovar;
                    created.Idsizes = item.SizeId;
                    created.Stock = item.Count;
                    db.ProductStocks.Add(created);
                    stocks.Add(created);
                }
                else
                {
                    found.Stock = item.Count;
                }
            }

            foreach (ProductStock stock in remove)
            {
                if (stocks.Contains(stock))
                {
                    db.ProductStocks.Remove(stock);
                    stocks.Remove(stock);
                }
            }
        }

        private class SizeCount
        {
            public int SizeId;
            public int Count;
        }

        private int NextStockId(ShopShoesContext db, List<ProductStock> stocks)
        {
            int stockId = 1;
            if (db.ProductStocks.Any())
            {
                stockId = db.ProductStocks.Max(item => item.Id) + 1;
            }

            foreach (ProductStock stock in stocks)
            {
                if (stock.Id >= stockId)
                {
                    stockId = stock.Id + 1;
                }
            }

            return stockId;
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
