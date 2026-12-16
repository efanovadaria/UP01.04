using System.Windows;
using Microsoft.EntityFrameworkCore;
using UP01._04.Models;

namespace UP01._04
{
    public partial class OrderEditWindow : Window
    {
        public static OrderEditWindow? Opened;

        private readonly int? orderId;
        private readonly OrdersWindow listWindow;

        public OrderEditWindow(int? id, OrdersWindow list)
        {
            InitializeComponent();
            orderId = id;
            listWindow = list;
            Opened = this;
            Closed += Window_Closed;
            PrepareForm();
            LoadLists();
            LoadOrder();
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            Opened = null;
        }

        private void PrepareForm()
        {
            if (orderId == null)
            {
                Title = "Добавление заказа";
                HeaderText.Text = "Добавление заказа";
                DeleteButton.Visibility = Visibility.Collapsed;
                OrderDatePicker.SelectedDate = DateTime.Today;
                IssueDatePicker.SelectedDate = DateTime.Today;
            }
            else
            {
                Title = "Редактирование заказа";
                HeaderText.Text = "Редактирование заказа";
            }
        }

        private void LoadLists()
        {
            try
            {
                ShopShoesContext db = new ShopShoesContext();
                StatusBox.ItemsSource = db.Statuses.OrderBy(item => item.Name).ToList();
                PvzBox.ItemsSource = db.Pvzs.OrderBy(item => item.Name).ToList();

                if (orderId == null && db.Orders.Any())
                {
                    int nextKod = db.Orders.Max(item => item.Kod) + 1;
                    ArticleBox.Text = nextKod.ToString();
                }

                if (orderId == null && db.Orders.Any() == false)
                {
                    ArticleBox.Text = "1";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить списки для заказа. Проверьте подключение к базе ShopShoes. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrder()
        {
            if (orderId == null)
            {
                return;
            }

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                Order? order = db.Orders.FirstOrDefault(item => item.Id == orderId.Value);
                if (order == null)
                {
                    MessageBox.Show("Заказ не найден. Вернитесь назад и обновите список.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ArticleBox.Text = order.Kod.ToString();
                OrderDatePicker.SelectedDate = order.DateOrder;
                IssueDatePicker.SelectedDate = order.DateDelivered;

                foreach (Status status in StatusBox.Items)
                {
                    if (status.Id == order.Idstatus)
                    {
                        StatusBox.SelectedItem = status;
                    }
                }

                foreach (Pvz pvz in PvzBox.Items)
                {
                    if (pvz.Id == order.Idpvz)
                    {
                        PvzBox.SelectedItem = pvz;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть заказ. Проверьте подключение к базе и нажмите «Назад». Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(ArticleBox.Text.Trim(), out int kod) == false || kod <= 0)
            {
                MessageBox.Show("Артикул заказа — целое число больше нуля. Пример: 911. Буквы и пустое поле не подходят.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (StatusBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус заказа из выпадающего списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (PvzBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите адрес пункта выдачи из выпадающего списка.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату заказа в календаре.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (IssueDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату выдачи в календаре. На списке заказов она показана как дата доставки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Status status = (Status)StatusBox.SelectedItem;
            Pvz pvz = (Pvz)PvzBox.SelectedItem;

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                int currentId = 0;
                if (orderId != null)
                {
                    currentId = orderId.Value;
                }

                bool articleUsed = db.Orders.Any(item => item.Kod == kod && item.Id != currentId);
                if (articleUsed)
                {
                    MessageBox.Show("Артикул " + kod + " уже занят другим заказом. Введите другой номер.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Order order;
                if (orderId == null)
                {
                    int newId = 1;
                    if (db.Orders.Any())
                    {
                        newId = db.Orders.Max(item => item.Id) + 1;
                    }

                    order = new Order();
                    order.Id = newId;
                    // В форме нет выбора клиента, поэтому заказ записываем на текущего администратора.
                    order.Iduser = listWindow.GetUserId();
                    db.Orders.Add(order);
                }
                else
                {
                    Order? found = db.Orders.FirstOrDefault(item => item.Id == orderId.Value);
                    if (found == null)
                    {
                        MessageBox.Show("Заказ уже удалён. Нажмите «Назад» и откройте список снова.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    order = found;
                }

                order.Kod = kod;
                order.Idstatus = status.Id;
                order.Idpvz = pvz.Id;
                order.DateOrder = OrderDatePicker.SelectedDate.Value;
                order.DateDelivered = IssueDatePicker.SelectedDate.Value;
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ. Проверьте данные и подключение к базе, затем нажмите «Сохранить» ещё раз. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            listWindow.LoadOrders();
            MessageBox.Show("Заказ сохранён. Список заказов уже обновлён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (orderId == null)
            {
                return;
            }

            bool deleted = listWindow.DeleteOrder(orderId.Value);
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
