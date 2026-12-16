using System.Windows;
using System.Windows.Threading;

namespace UP01._04
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += App_Error;
        }

        // Любая неожиданная ошибка показывается окном и не закрывает программу.
        private void App_Error(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show("Произошла непредвиденная ошибка: " + e.Exception.Message + ". Повторите действие. Если ошибка останется, проверьте, что база ShopShoes доступна.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
