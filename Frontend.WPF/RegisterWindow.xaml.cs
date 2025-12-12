using System.Windows;
using Frontend.WPF.Services;

namespace Frontend.WPF
{
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private async void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUser.Text) || string.IsNullOrWhiteSpace(txtPass.Password))
            {
                MessageBox.Show("Rellena todos los campos.");
                return;
            }

            if (await ApiService.RegisterAsync(txtUser.Text, txtPass.Password))
            {
                MessageBox.Show("Cuenta creada. Inicia sesión.");
                new LoginWindow().Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Error al registrar.");
            }
        }

        private void BtnVolver_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }
    }
}