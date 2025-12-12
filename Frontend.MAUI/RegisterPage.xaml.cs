using Frontend.MAUI.Services;

namespace Frontend.MAUI
{
    public partial class RegisterPage : ContentPage
    {
        public RegisterPage()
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
            OnRegisterClicked(sender, e);
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUser.Text) || string.IsNullOrWhiteSpace(txtPass.Text))
            {
                ShowError("Rellena todos los campos");
                return;
            }

            if (txtPass.Text.Length < 4)
            {
                ShowError("La contraseña es muy corta");
                return;
            }

            btnRegister.IsEnabled = false;
            loading.IsRunning = true;
            lblError.Text = "";

            bool exito = await ApiService.RegisterAsync(txtUser.Text, txtPass.Text);

            loading.IsRunning = false;
            btnRegister.IsEnabled = true;

            if (exito)
            {
                await DisplayAlert("Éxito", "Cuenta creada correctamente. Inicia sesión.", "Ir al Login");
                await Shell.Current.GoToAsync("..", animate: false);
            }
            else
            {
                ShowError("Error: El usuario ya existe o falló la conexión");
            }
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("..", animate: false);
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
