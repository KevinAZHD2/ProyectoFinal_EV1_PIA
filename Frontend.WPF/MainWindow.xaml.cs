using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Frontend.WPF.Services;
using Shared.Models;

namespace Frontend.WPF
{
    public partial class MainWindow : Window
    {
        private int paginaActual = 1;
        private const int elementosPorPagina = 100;
        private int totalAnimesEnBBDD = 0;
        private string busquedaActual = "";

        // Referencia a la ventana del chat para cerrarla cuando se cierre esta
        private ChatWindow? _chatWindow;

        public ObservableCollection<Anime> ListaAnimes { get; set; } = new ObservableCollection<Anime>();

        public MainWindow()
        {
            InitializeComponent();
            listAnimes.ItemsSource = ListaAnimes;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            lblUser.Text = ApiService.Usuario;
            lblRole.Text = ApiService.Rol == "Admin" ? "ADMINISTRADOR" : "USUARIO";

            if (ApiService.Rol != "Admin")
            {
                btnAñadir.IsEnabled = false; btnAñadir.Opacity = 0.3;
                btnEditar.IsEnabled = false; btnEditar.Opacity = 0.3;
                btnEliminar.IsEnabled = false; btnEliminar.Opacity = 0.3;
            }

            // Cargar el estado actual de la persistencia
            await CargarEstadoPersistencia();
            
            await CargarMasAnimes();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            
            // Cerrar la ventana de chat si está abierta
            if (_chatWindow != null && _chatWindow.IsLoaded)
            {
                _chatWindow.Close();
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5) BtnRefrescar_Click(null, null);
        }

        private async Task CargarMasAnimes()
        {
            loadingOverlay.Visibility = Visibility.Visible;
            btnCargarMas.IsEnabled = false;

            var (nuevos, total) = await ApiService.GetAnimesAsync(paginaActual, elementosPorPagina, busquedaActual);
            totalAnimesEnBBDD = total;

            if (nuevos != null && nuevos.Count > 0)
            {
                foreach (var anime in nuevos) ListaAnimes.Add(anime);
                paginaActual++;
                btnCargarMas.Content = $"CARGAR MÁS ({ListaAnimes.Count} / {totalAnimesEnBBDD})";
                btnCargarMas.IsEnabled = true;
            }
            else
            {
                btnCargarMas.Content = "Fin del Catálogo";
                btnCargarMas.IsEnabled = false;
            }

            loadingOverlay.Visibility = Visibility.Collapsed;
        }

        private async Task CargarEstadoPersistencia()
        {
            try
            {
                var storageType = await ApiService.GetStorageTypeAsync();
                togglePersistencia.IsChecked = storageType == "MySQL";
                lblPersistencia.Text = storageType == "MySQL" ? "MySQL" : "Memoria";
            }
            catch
            {
                togglePersistencia.IsChecked = true;
                lblPersistencia.Text = "MySQL";
            }
        }

        private async void TogglePersistencia_Click(object sender, RoutedEventArgs e)
        {
            loadingOverlay.Visibility = Visibility.Visible;
            
            try
            {
                bool useMySQL = togglePersistencia.IsChecked == true;
                var result = await ApiService.SetStorageTypeAsync(useMySQL);
                
                if (result)
                {
                    lblPersistencia.Text = useMySQL ? "MySQL" : "Memoria";
                    
                    // Recargar la lista de animes con el nuevo repositorio
                    paginaActual = 1;
                    ListaAnimes.Clear();
                    await CargarMasAnimes();
                }
                else
                {
                    // Revertir el toggle si falla
                    togglePersistencia.IsChecked = !useMySQL;
                }
            }
            catch
            {
                // Si hay error, revertir silenciosamente
                togglePersistencia.IsChecked = !(togglePersistencia.IsChecked == true);
            }
            finally
            {
                loadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnImportarMySQL_Click(object sender, RoutedEventArgs e)
        {
            loadingOverlay.Visibility = Visibility.Visible;
            
            try
            {
                var (success, count) = await ApiService.ImportToMySQLAsync();
                
                if (success)
                {
                    MessageBox.Show($"Se importaron {count} animes a MySQL.", 
                        "Importación Completada", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("No se pudieron importar los datos a MySQL.", 
                        "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                loadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnImportarMemoria_Click(object sender, RoutedEventArgs e)
        {
            loadingOverlay.Visibility = Visibility.Visible;
            
            try
            {
                var (success, count) = await ApiService.ImportToMemoryAsync();
                
                if (success)
                {
                    MessageBox.Show($"Se cargaron {count} animes en memoria desde el CSV.", 
                        "Carga Completada", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Recargar la lista si estamos en modo memoria
                    if (togglePersistencia.IsChecked == false)
                    {
                        paginaActual = 1;
                        ListaAnimes.Clear();
                        await CargarMasAnimes();
                    }
                }
                else
                {
                    MessageBox.Show("No se pudieron cargar los datos en memoria.", 
                        "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                loadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            busquedaActual = txtBuscar.Text;
            paginaActual = 1;
            ListaAnimes.Clear();
            await CargarMasAnimes();
        }

        private void TxtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) BtnBuscar_Click(sender, e);
        }

        private async void BtnCargarMas_Click(object sender, RoutedEventArgs e)
        {
            await CargarMasAnimes();
        }

        private async void BtnRefrescar_Click(object sender, RoutedEventArgs e)
        {
            txtBuscar.Text = "";
            busquedaActual = "";
            paginaActual = 1;
            ListaAnimes.Clear();
            await CargarMasAnimes();
        }

        private void ListAnimes_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var seleccionado = listAnimes.SelectedItem as Anime;
            if (seleccionado == null) return;

            if (ApiService.Rol == "Admin")
            {
                var form = new AnimeFormWindow(seleccionado);
                if (form.ShowDialog() == true) BtnRefrescar_Click(null, null);
            }
            else
            {
                new DetailWindow(seleccionado).ShowDialog();
            }
        }

        private void BtnNuevo_Click(object sender, RoutedEventArgs e)
        {
            if (ApiService.Rol != "Admin") return;
            var form = new AnimeFormWindow(null);
            if (form.ShowDialog() == true) BtnRefrescar_Click(null, null);
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (ApiService.Rol != "Admin") return;
            var seleccionado = listAnimes.SelectedItem as Anime;
            if (seleccionado == null) { MessageBox.Show("Selecciona un anime."); return; }
            var form = new AnimeFormWindow(seleccionado);
            if (form.ShowDialog() == true) BtnRefrescar_Click(null, null);
        }

        private async void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (ApiService.Rol != "Admin") return;
            var seleccionado = listAnimes.SelectedItem as Anime;
            if (seleccionado == null) { MessageBox.Show("Selecciona un anime."); return; }

            if (MessageBox.Show($"¿Eliminar '{seleccionado.Title}'?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                loadingOverlay.Visibility = Visibility.Visible;
                if (await ApiService.DeleteAnimeAsync(seleccionado.MyAnimeListId))
                    ListaAnimes.Remove(seleccionado);
                loadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnChat_Click(object sender, RoutedEventArgs e)
        {
            // Si ya hay una ventana de chat abierta, traerla al frente
            if (_chatWindow != null && _chatWindow.IsLoaded)
            {
                _chatWindow.Activate();
                return;
            }
            
            // Crear nueva ventana de chat
            _chatWindow = new ChatWindow();
            _chatWindow.Owner = this; // Hace que se cierre con la ventana principal
            _chatWindow.Show();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }
    }
}