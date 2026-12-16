using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using UP01._04.Models;

namespace UP01._04
{
    public partial class OrdersWindow : Window
    {
        private User currentUser;
        private List<Order> allOrders = new List<Order>();

        public OrdersWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            ShowRole();
            LoadOrders();
        }

        public int GetUserId()
        {
            return currentUser.Id;
        }

        private void ShowRole()
        {
            string fio = currentUser.Surname + " " + currentUser.Name + " " + currentUser.LastName;
            string role = currentUser.IdroleNavigation.Role1;
            Title = "Список заказов — " + role;
            RoleText.Text = "Интерфейс: " + role;
            FioText.Text = fio;

            if (IsAdmin() == false)
            {
                AddButton.Visibility = Visibility.Collapsed;
            }
        }

        private bool IsAdmin()
        {
            return currentUser.IdroleNavigation.Role1 == "Администратор";
        }

        public void LoadOrders()
        {
            try
            {
                ShopShoesContext db = new ShopShoesContext();
                IQueryable<Order> query = db.Orders.Include(item => item.IdstatusNavigation);
                query = query.Include(item => item.IdpvzNavigation);
                allOrders = query.OrderBy(item => item.Id).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить заказы. Проверьте, что SQL Server запущен и база ShopShoes доступна. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ShowList();
        }

        private void ShowList()
        {
            CardsPanel.Children.Clear();

            foreach (Order order in allOrders)
            {
                Border card = CreateCard(order);
                CardsPanel.Children.Add(card);
            }
        }

        private Border CreateCard(Order order)
        {
            Border card = new Border();
            card.BorderBrush = Brushes.Black;
            card.BorderThickness = new Thickness(1);
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Padding = new Thickness(8);
            card.Background = Brushes.White;
            card.Tag = order.Id;
            card.Cursor = Cursors.Hand;
            card.MouseLeftButtonUp += Card_MouseLeftButtonUp;

            Grid grid = new Grid();
            ColumnDefinition leftColumn = new ColumnDefinition();
            leftColumn.Width = new GridLength(1, GridUnitType.Star);
            ColumnDefinition rightColumn = new ColumnDefinition();
            rightColumn.Width = new GridLength(190);
            grid.ColumnDefinitions.Add(leftColumn);
            grid.ColumnDefinitions.Add(rightColumn);

            Border left = new Border();
            left.BorderBrush = Brushes.Black;
            left.BorderThickness = new Thickness(1);
            left.Padding = new Thickness(8);
            left.Margin = new Thickness(0, 0, 8, 0);

            StackPanel info = new StackPanel();
            TextBlock article = new TextBlock();
            article.FontWeight = FontWeights.Bold;
            article.Text = "Артикул заказа: " + order.Kod;
            article.Margin = new Thickness(0, 2, 0, 2);
            info.Children.Add(article);
            AddLine(info, "Статус заказа: " + order.IdstatusNavigation.Name);
            AddLine(info, "Адрес пункта выдачи: " + order.IdpvzNavigation.Name);
            AddLine(info, "Дата заказа: " + order.DateOrder.ToString("dd.MM.yyyy"));
            left.Child = info;
            Grid.SetColumn(left, 0);

            Border right = new Border();
            right.BorderBrush = Brushes.Black;
            right.BorderThickness = new Thickness(1);
            right.Padding = new Thickness(8);
            StackPanel delivery = new StackPanel();
            delivery.VerticalAlignment = VerticalAlignment.Center;
            TextBlock deliveryLabel = new TextBlock();
            deliveryLabel.Text = "Дата доставки";
            deliveryLabel.HorizontalAlignment = HorizontalAlignment.Center;
            deliveryLabel.TextAlignment = TextAlignment.Center;
            TextBlock deliveryDate = new TextBlock();
            deliveryDate.Text = order.DateDelivered.ToString("dd.MM.yyyy");
            deliveryDate.HorizontalAlignment = HorizontalAlignment.Center;
            deliveryDate.Margin = new Thickness(0, 8, 0, 0);
            delivery.Children.Add(deliveryLabel);
            delivery.Children.Add(deliveryDate);

            if (IsAdmin())
            {
                Button deleteButton = new Button();
                deleteButton.Content = "Удалить";
                deleteButton.Margin = new Thickness(0, 12, 0, 0);
                deleteButton.Padding = new Thickness(8, 4, 8, 4);
                deleteButton.Tag = order.Id;
                deleteButton.Click += DeleteButton_Click;
                delivery.Children.Add(deleteButton);
            }

            right.Child = delivery;
            Grid.SetColumn(right, 1);

            grid.Children.Add(left);
            grid.Children.Add(right);
            card.Child = grid;
            return card;
        }

        private void AddLine(StackPanel panel, string text)
        {
            TextBlock line = new TextBlock();
            line.Text = text;
            line.TextWrapping = TextWrapping.Wrap;
            line.Margin = new Thickness(0, 2, 0, 2);
            panel.Children.Add(line);
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (IsClickOnButton(e.OriginalSource))
            {
                return;
            }

            if (IsAdmin() == false)
            {
                MessageBox.Show("Редактировать заказ может только администратор. Войдите под учётной записью администратора.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                MessageBox.Show("Добавлять и редактировать заказы может только администратор. Войдите под учётной записью администратора.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OrderEditWindow.Opened != null)
            {
                MessageBox.Show("Уже открыто окно заказа. Закройте его кнопкой «Назад», и только потом открывайте другой заказ.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                OrderEditWindow.Opened.Activate();
                return;
            }

            OrderEditWindow window = new OrderEditWindow(id, this);
            window.Show();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            int id = (int)button.Tag;
            DeleteOrder(id);
        }

        public bool DeleteOrder(int id)
        {
            if (IsAdmin() == false)
            {
                MessageBox.Show("Удалять заказы может только администратор.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            string article = "";
            foreach (Order item in allOrders)
            {
                if (item.Id == id)
                {
                    article = item.Kod.ToString();
                }
            }

            MessageBoxResult answer = MessageBox.Show("Удалить заказ с артикулом " + article + "? Вернуть его будет нельзя. Товары из этого заказа тоже будут убраны из заказа.", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return false;
            }

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                Order? order = db.Orders.FirstOrDefault(item => item.Id == id);
                if (order == null)
                {
                    MessageBox.Show("Заказ уже удалён. Список сейчас обновится.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadOrders();
                    return false;
                }

                // Сначала убираем строки заказа, иначе база не даст удалить сам заказ.
                List<OrderProduct> lines = db.OrderProducts.Where(item => item.Idorder == id).ToList();
                db.OrderProducts.RemoveRange(lines);
                db.SaveChanges();
                db.Orders.Remove(order);
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить заказ. Проверьте подключение к базе и повторите попытку. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            LoadOrders();
            MessageBox.Show("Заказ с артикулом " + article + " удалён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            return true;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrderEditWindow.Opened != null)
            {
                MessageBox.Show("Сначала закройте окно заказа кнопкой «Назад».", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                OrderEditWindow.Opened.Activate();
                return;
            }

            TovaryWindow window = new TovaryWindow(currentUser);
            window.Show();
            this.Close();
        }
    }
}
