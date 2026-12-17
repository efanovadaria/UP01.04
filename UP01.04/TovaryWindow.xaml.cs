using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using UP01._04.Models;

namespace UP01._04
{
    public partial class TovaryWindow : Window
    {
        private User? currentUser;
        private List<Tovar> allTovars = new List<Tovar>();
        private bool isReady;

        public TovaryWindow(User? user)
        {
            InitializeComponent();
            currentUser = user;
            ShowRole();
            LoadFilters();
            isReady = true;
            LoadTovars();
        }

        private void ShowRole()
        {
            if (currentUser == null)
            {
                Title = "Список товаров — гость";
                TitleText.Text = "Список товаров";
                RoleText.Text = "Интерфейс гостя";
                FioText.Text = "Гость";
                FilterPanel.Visibility = Visibility.Collapsed;
                return;
            }

            string fio = currentUser.Surname + " " + currentUser.Name + " " + currentUser.LastName;
            string role = currentUser.IdroleNavigation.Role1;
            Title = "Список товаров — " + role;
            TitleText.Text = "Список товаров";
            RoleText.Text = "Интерфейс: " + role;
            FioText.Text = fio;

            if (IsManagerOrAdmin() == false)
            {
                FilterPanel.Visibility = Visibility.Collapsed;
            }

            if (IsAdmin() == false)
            {
                AddButton.Visibility = Visibility.Collapsed;
            }

            if (IsManagerOrAdmin())
            {
                OrdersButton.Visibility = Visibility.Visible;
            }
        }

        private bool IsAdmin()
        {
            if (currentUser == null)
            {
                return false;
            }

            return currentUser.IdroleNavigation.Role1 == "Администратор";
        }

        private bool IsManagerOrAdmin()
        {
            if (currentUser == null)
            {
                return false;
            }

            string role = currentUser.IdroleNavigation.Role1;
            if (role == "Администратор")
            {
                return true;
            }

            if (role == "Менеджер")
            {
                return true;
            }

            return false;
        }

        private void LoadFilters()
        {
            SortBox.SelectedIndex = 0;

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                List<Supplier> suppliers = db.Suppliers.OrderBy(item => item.Name).ToList();

                Supplier all = new Supplier();
                all.Id = 0;
                all.Name = "Все поставщики";
                SupplierFilterBox.Items.Add(all);

                foreach (Supplier supplier in suppliers)
                {
                    SupplierFilterBox.Items.Add(supplier);
                }

                SupplierFilterBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список поставщиков. Проверьте подключение к базе ShopShoes. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void LoadTovars()
        {
            try
            {
                ShopShoesContext db = new ShopShoesContext();
                IQueryable<Tovar> query = db.Tovars.Include(item => item.IdcateogryNavigation);
                query = query.Include(item => item.IdmanufactureNavigation);
                query = query.Include(item => item.IdsupplierNavigation);
                query = query.Include(item => item.ProductStocks);
                query = query.Include(item => item.Idsizes);
                allTovars = query.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить товары. Проверьте, что SQL Server запущен и база ShopShoes доступна. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ShowList();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (isReady == false)
            {
                return;
            }

            ShowList();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isReady == false)
            {
                return;
            }

            ShowList();
        }

        private void ShowList()
        {
            CardsPanel.Children.Clear();

            int supplierId = 0;
            if (SupplierFilterBox.SelectedItem is Supplier selectedSupplier)
            {
                supplierId = selectedSupplier.Id;
            }

            // Каждое слово ищется по всем текстовым полям сразу.
            string search = SearchBox.Text.Trim().ToLower();
            string[] words = search.Split(' ');

            List<Tovar> list = new List<Tovar>();
            foreach (Tovar tovar in allTovars)
            {
                if (supplierId != 0 && tovar.Idsupplier != supplierId)
                {
                    continue;
                }

                if (IsTextMatch(tovar, words))
                {
                    list.Add(tovar);
                }
            }

            // Выбранная сортировка не сбрасывается при новом поиске или фильтре.
            if (SortBox.SelectedIndex == 1)
            {
                list = list.OrderBy(item => GetStock(item)).ToList();
            }

            if (SortBox.SelectedIndex == 2)
            {
                list = list.OrderByDescending(item => GetStock(item)).ToList();
            }

            foreach (Tovar tovar in list)
            {
                Border card = CreateCard(tovar);
                CardsPanel.Children.Add(card);
            }
        }

        private bool IsTextMatch(Tovar tovar, string[] words)
        {
            string photo = "";
            if (tovar.Photo != null)
            {
                photo = tovar.Photo;
            }

            string allText = tovar.Name + " " + tovar.Description + " " + tovar.Articul + " " + tovar.EdinizaIzmerenia + " " + photo;
            allText = allText + " " + tovar.IdcateogryNavigation.Name;
            allText = allText + " " + tovar.IdmanufactureNavigation.Name;
            allText = allText + " " + tovar.IdsupplierNavigation.Name;
            allText = allText.ToLower();

            foreach (string word in words)
            {
                if (word == "")
                {
                    continue;
                }

                if (allText.Contains(word) == false)
                {
                    return false;
                }
            }

            return true;
        }

        private int GetStock(Tovar tovar)
        {
            int kolichestvo = 0;
            foreach (ProductStock stock in tovar.ProductStocks)
            {
                kolichestvo = kolichestvo + stock.Stock;
            }

            return kolichestvo;
        }

        private Border CreateCard(Tovar tovar)
        {
            int kolichestvo = GetStock(tovar);
            decimal cena = tovar.Price;
            decimal skidka = tovar.Sale;
            decimal novayaCena = cena - (cena * skidka / 100);

            Border card = new Border();
            card.BorderBrush = Brushes.Gray;
            card.BorderThickness = new Thickness(1);
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Padding = new Thickness(10);
            card.Tag = tovar.Id;
            card.Cursor = Cursors.Hand;
            card.MouseLeftButtonUp += Card_MouseLeftButtonUp;

            if (kolichestvo == 0)
            {
                card.Background = Brushes.LightBlue;
            }
            else if (skidka > 15)
            {
                card.Background = new SolidColorBrush(Color.FromRgb(0x2E, 0x8B, 0x57));
            }
            else
            {
                card.Background = Brushes.White;
            }

            Grid grid = new Grid();
            ColumnDefinition photoColumn = new ColumnDefinition();
            photoColumn.Width = new GridLength(110);
            ColumnDefinition textColumn = new ColumnDefinition();
            textColumn.Width = new GridLength(1, GridUnitType.Star);
            ColumnDefinition saleColumn = new ColumnDefinition();
            saleColumn.Width = GridLength.Auto;
            grid.ColumnDefinitions.Add(photoColumn);
            grid.ColumnDefinitions.Add(textColumn);
            grid.ColumnDefinitions.Add(saleColumn);

            Border photo = new Border();
            photo.Width = 90;
            photo.Height = 90;
            photo.Background = Brushes.White;
            photo.BorderBrush = Brushes.Black;
            photo.BorderThickness = new Thickness(1);
            photo.VerticalAlignment = VerticalAlignment.Center;
            Image photoImage = new Image();
            photoImage.Width = 90;
            photoImage.Height = 90;
            photoImage.Stretch = Stretch.Uniform;
            photoImage.Source = LoadPhoto(tovar.Photo);
            photo.Child = photoImage;
            Grid.SetColumn(photo, 0);

            StackPanel info = new StackPanel();
            info.Margin = new Thickness(10, 0, 10, 0);
            AddLine(info, "Наименование:", tovar.Name);
            AddLine(info, "Категория:", tovar.IdcateogryNavigation.Name);
            AddLine(info, "Описание:", tovar.Description);
            AddLine(info, "Производитель:", tovar.IdmanufactureNavigation.Name);
            AddLine(info, "Поставщик:", tovar.IdsupplierNavigation.Name);
            AddPrice(info, cena, novayaCena, skidka);
            AddLine(info, "Единица измерения:", tovar.EdinizaIzmerenia);
            AddLine(info, "Количество на складе:", kolichestvo.ToString());
            AddLine(info, "Размеры:", SizesText(tovar));
            AddLine(info, "Скидка:", skidka.ToString("0.##") + "%");
            Grid.SetColumn(info, 1);

            StackPanel right = new StackPanel();
            right.VerticalAlignment = VerticalAlignment.Center;
            TextBlock saleText = new TextBlock();
            saleText.Text = skidka.ToString("0.##") + "%";
            saleText.FontSize = 28;
            saleText.HorizontalAlignment = HorizontalAlignment.Center;
            saleText.Margin = new Thickness(10, 0, 10, 0);
            right.Children.Add(saleText);

            if (IsAdmin())
            {
                Button deleteButton = new Button();
                deleteButton.Content = "Удалить";
                deleteButton.Margin = new Thickness(10, 8, 10, 0);
                deleteButton.Padding = new Thickness(8, 4, 8, 4);
                deleteButton.Tag = tovar.Id;
                deleteButton.Click += DeleteButton_Click;
                right.Children.Add(deleteButton);
            }

            Grid.SetColumn(right, 2);
            grid.Children.Add(photo);
            grid.Children.Add(info);
            grid.Children.Add(right);
            card.Child = grid;
            return card;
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

        private string SizesText(Tovar tovar)
        {
            List<double> numbers = new List<double>();
            foreach (var size in tovar.Idsizes)
            {
                if (numbers.Contains(size.Sizes) == false)
                {
                    numbers.Add(size.Sizes);
                }
            }

            numbers.Sort();
            if (numbers.Count == 0)
            {
                return "нет";
            }

            string text = "";
            foreach (double number in numbers)
            {
                int count = 0;
                foreach (var size in tovar.Idsizes)
                {
                    if (size.Sizes != number)
                    {
                        continue;
                    }

                    foreach (ProductStock stock in tovar.ProductStocks)
                    {
                        if (stock.Idsizes == size.Id)
                        {
                            count = count + stock.Stock;
                        }
                    }
                }

                if (text != "")
                {
                    text = text + ", ";
                }

                text = text + number.ToString("0.#") + " — " + count + " шт.";
            }

            return text;
        }

        private void AddLine(StackPanel panel, string label, string value)
        {
            TextBlock line = new TextBlock();
            line.Text = label + " " + value;
            line.TextWrapping = TextWrapping.Wrap;
            line.Margin = new Thickness(0, 2, 0, 2);
            panel.Children.Add(line);
        }

        private void AddPrice(StackPanel panel, decimal cena, decimal novayaCena, decimal skidka)
        {
            StackPanel pricePanel = new StackPanel();
            pricePanel.Orientation = Orientation.Horizontal;
            pricePanel.Margin = new Thickness(0, 2, 0, 2);

            TextBlock oldPrice = new TextBlock();
            oldPrice.Text = "Цена: " + cena.ToString("0.00") + " руб.";
            pricePanel.Children.Add(oldPrice);

            if (skidka > 0)
            {
                oldPrice.Foreground = Brushes.Red;
                oldPrice.TextDecorations = TextDecorations.Strikethrough;

                TextBlock newPrice = new TextBlock();
                newPrice.Text = "  " + novayaCena.ToString("0.00") + " руб.";
                newPrice.Foreground = Brushes.Black;
                pricePanel.Children.Add(newPrice);
            }

            panel.Children.Add(pricePanel);
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (IsClickOnButton(e.OriginalSource))
            {
                return;
            }

            if (IsAdmin() == false)
            {
                MessageBox.Show("Редактировать товар может только администратор. Войдите под учётной записью администратора.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Border card = (Border)sender;
            int id = (int)card.Tag;
            OpenEdit(id);
        }

        // Клик по кнопке «Удалить» не должен ещё и открывать редактирование.
        private bool IsClickOnButton(object source)
        {
            DependencyObject? current = source as DependencyObject;
            while (current != null)
            {
                if (current is Button)
                {
                    return true;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return false;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEdit(null);
        }

        private void OpenEdit(int? id)
        {
            if (IsAdmin() == false)
            {
                MessageBox.Show("Добавлять и редактировать товары может только администратор. Войдите под учётной записью администратора.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (TovarEditWindow.Opened != null)
            {
                MessageBox.Show("Уже открыто окно товара. Закройте его кнопкой «Назад», и только потом открывайте другой товар.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                TovarEditWindow.Opened.Activate();
                return;
            }

            TovarEditWindow window = new TovarEditWindow(id, this);
            window.Show();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            int id = (int)button.Tag;
            DeleteTovar(id);
        }

        public bool DeleteTovar(int id)
        {
            if (IsAdmin() == false)
            {
                MessageBox.Show("Удалять товары может только администратор.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            string name = "этот товар";
            foreach (Tovar item in allTovars)
            {
                if (item.Id == id)
                {
                    name = item.Name;
                }
            }

            MessageBoxResult answer = MessageBox.Show("Удалить товар «" + name + "»? Вернуть его будет нельзя.", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return false;
            }

            string? photo = null;

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                bool inOrder = db.OrderProducts.Any(item => item.Idtovar == id);
                if (inOrder)
                {
                    MessageBox.Show("Товар «" + name + "» есть в заказе, поэтому удалить его нельзя. Удаление возможно только для товара, которого нет ни в одном заказе.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                Tovar? tovar = db.Tovars.Include(item => item.Idsizes).FirstOrDefault(item => item.Id == id);
                if (tovar == null)
                {
                    MessageBox.Show("Товар уже удалён. Список сейчас обновится.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadTovars();
                    return false;
                }

                photo = tovar.Photo;
                List<ProductStock> stocks = db.ProductStocks.Where(item => item.Idtovar == id).ToList();
                db.ProductStocks.RemoveRange(stocks);
                db.SaveChanges();

                // Связь с размерами тоже нужно убрать, иначе база не даст удалить товар.
                tovar.Idsizes.Clear();
                db.SaveChanges();
                db.Tovars.Remove(tovar);
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить товар. Проверьте подключение к базе и повторите попытку. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            DeletePhotoFile(photo);
            LoadTovars();
            MessageBox.Show("Товар «" + name + "» удалён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            return true;
        }

        private void DeletePhotoFile(string? photo)
        {
            try
            {
                PhotoFiles.DeleteUploaded(photo);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Товар удалён, но старый файл фото удалить не удалось: " + ex.Message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (TovarEditWindow.Opened != null)
            {
                MessageBox.Show("Сначала закройте окно товара кнопкой «Назад».", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                TovarEditWindow.Opened.Activate();
                return;
            }

            if (currentUser == null)
            {
                return;
            }

            OrdersWindow window = new OrdersWindow(currentUser);
            window.Show();
            this.Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (TovarEditWindow.Opened != null)
            {
                MessageBox.Show("Сначала закройте окно товара кнопкой «Назад».", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                TovarEditWindow.Opened.Activate();
                return;
            }

            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }
    }
}
