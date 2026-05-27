using System.Windows;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.Windows
{
    
    public partial class AuthWindow : Window
    {
        public AuthWindow()
        {
            InitializeComponent();
            DbManager.EnsureSchema();
            LoginBox.Focus();
        }

        
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login    = LoginBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Введите логин и пароль.\nЛибо войдите как гость.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            User? user;
            try
            {
                user = DbManager.AuthenticateUser(login, password);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(
                    "Ошибка обращения к базе данных:\n" + ex.Message,
                    "Ошибка БД",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            if (user == null)
            {
                MessageBox.Show(
                    "Неверный логин или пароль.\nПроверьте введённые данные и попробуйте снова.",
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                PasswordBox.Clear();
                PasswordBox.Focus();
                return;
            }

            OpenMain(user);
        }

        
        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            var guest = new User { UserId = 0, FullName = "Гость", RoleName = "Гость" };
            OpenMain(guest);
        }

        
        private void OpenMain(User user)
        {
            var main = new ProductCatalogWindow(user);
            main.Show();
            this.Close();
        }
    }
}
