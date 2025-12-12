using Frontend.MAUI.Services;

namespace Frontend.MAUI
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Agregar manejador para Enter en campos de texto
            txtUser.Completed += TxtField_Completed;
            txtPass.Completed += TxtField_Completed;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            txtUser.Completed -= TxtField_Completed;
            txtPass.Completed -= TxtField_Completed;
        }

        private void TxtField_Completed(object sender, EventArgs e)
        {
            OnLoginClicked(sender, e);
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUser.Text) || string.IsNullOrWhiteSpace(txtPass.Text))
            {
                ShowError("Introduce usuario y contraseña");
                return;
            }

            btnLogin.IsEnabled = false;
            loading.IsRunning = true;
            lblError.Text = "";

            bool exito = await ApiService.LoginAsync(txtUser.Text, txtPass.Text);

            loading.IsRunning = false;
            btnLogin.IsEnabled = true;

            if (exito)
            {
                await Shell.Current.GoToAsync($"///{nameof(CatalogPage)}");
            }
            else
            {
                ShowError("Credenciales incorrectas o error de conexión");
            }
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(RegisterPage), animate: false);
        }

        private async void ShowError(string mensaje)
        {
            lblError.Text = mensaje;
            await Task.Delay(3000);

            if (lblError.Text == mensaje)
            {
                lblError.Text = "";
            }
        }
    }
}
