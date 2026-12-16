using System.Windows;
using Microsoft.EntityFrameworkCore;
using UP01._04.Models;

namespace UP01._04
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void EnterButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text;
            string password = PasswordBox.Password;

            if (login == "")
            {
                MessageBox.Show("Введите логин в верхнее поле. Пустой логин войти не позволяет.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (password == "")
            {
                MessageBox.Show("Введите пароль. Пустой пароль войти не позволяет.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            User? user = null;

            try
            {
                ShopShoesContext db = new ShopShoesContext();
                user = db.Users.Include(item => item.IdroleNavigation).FirstOrDefault(item => item.Login == login && item.Password == password);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к базе ShopShoes. Проверьте, что SQL Server запущен. Подробности: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль. Проверьте раскладку клавиатуры и повторите ввод. Можно нажать «Войти как гость» и открыть список без входа.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            TovaryWindow window = new TovaryWindow(user);
            window.Show();
            this.Close();
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            TovaryWindow window = new TovaryWindow(null);
            window.Show();
            this.Close();
        }
    }
}
