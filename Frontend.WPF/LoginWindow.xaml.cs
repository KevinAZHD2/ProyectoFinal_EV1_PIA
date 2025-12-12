using System.Windows;
using Frontend.WPF.Services;

namespace Frontend.WPF
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            btnLogin.IsEnabled = false;
            lblError.Text = "";

            if (await ApiService.LoginAsync(txtUser.Text, txtPass.Password))
            {
                new MainWindow().Show();
                this.Close();
            }
            else
            {
                lblError.Text = "Usuario o contraseña incorrectos.";
                btnLogin.IsEnabled = true;
            }
        }

        private void TxtRegister_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            new RegisterWindow().Show();
            this.Close();
        }
    }
}