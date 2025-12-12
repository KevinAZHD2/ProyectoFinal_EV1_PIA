using Frontend.MAUI.Services;
using Shared.Models;
using System.Collections.ObjectModel;

#if WINDOWS
using Microsoft.UI.Xaml.Input;
#endif

namespace Frontend.MAUI
{
    public partial class CatalogPage : ContentPage
    {
        public static bool DebeRefrescar = false;

        private int paginaActual = 1;
        private const int elementosPorPagina = 100;
        private int totalAnimesEnBBDD = 0;
        private string busquedaActual = "";
        private bool cargando = false;

        public ObservableCollection<Anime> ListaAnimes { get; set; } = new ObservableCollection<Anime>();

        public CatalogPage()
        {
            InitializeComponent();
            cvAnimes.ItemsSource = ListaAnimes;

#if WINDOWS
            this.Loaded += (s, e) => 
            {
                if (this.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement nativeView)
                {
                    nativeView.KeyDown += (sender, args) => 
                    {
                        if (args.Key == Windows.System.VirtualKey.F5) _ = RefrescarLista();
                    };
                }
            };
#endif
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            btnAddAdmin.IsVisible = ApiService.Rol == "Admin";

            if (ListaAnimes.Count == 0)
            {
                await CargarDatos();
            }
            else if (DebeRefrescar)
            {
                DebeRefrescar = false;
                await RefrescarLista();
            }
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);
            if (width <= 0) return;

            double anchoTarjeta = DeviceInfo.Idiom == DeviceIdiom.Phone ? 160 : 190;
            int columnas = (int)((width - 30) / anchoTarjeta);

            if (columnas < 2) columnas = 2;
            if (columnas > 8) columnas = 8;

            if (glAnimes.Span != columnas) glAnimes.Span = columnas;
        }

        private async Task CargarDatos()
        {
            if (cargando || (totalAnimesEnBBDD > 0 && ListaAnimes.Count >= totalAnimesEnBBDD && totalAnimesEnBBDD != 0)) return;

            cargando = true;

            if (ListaAnimes.Count == 0)
            {
                loadingOverlay.IsVisible = true;
                emptyStateView.IsVisible = false;
                footerLayout.IsVisible = false;
            }
            else
            {
                loadingOverlay.IsVisible = false;
                footerLayout.IsVisible = true;
                lblBotonTexto.Text = "CARGANDO...";
                btnCargarMas.IsEnabled = false;
            }

            try
            {
                var (nuevos, total) = await ApiService.GetAnimesAsync(paginaActual, elementosPorPagina, busquedaActual);
                totalAnimesEnBBDD = total;

                if (nuevos != null && nuevos.Count > 0)
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        foreach (var anime in nuevos) ListaAnimes.Add(anime);
                    });
                    paginaActual++;
                }

                ActualizarEstadoBoton();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Error al cargar: {ex.Message}", "OK");
            }
            finally
            {
                loadingOverlay.IsVisible = false;
                cargando = false;
            }
        }

        private void ActualizarEstadoBoton()
        {
            bool hayAnimes = ListaAnimes.Count > 0;

            if (!hayAnimes)
            {
                emptyStateView.IsVisible = true;
                footerLayout.IsVisible = false;
                cvAnimes.IsVisible = false;
            }
            else
            {
                emptyStateView.IsVisible = false;
                cvAnimes.IsVisible = true;
                footerLayout.IsVisible = true;

                lblContador.Text = $"{ListaAnimes.Count} / {totalAnimesEnBBDD} animes";

                if (ListaAnimes.Count >= totalAnimesEnBBDD && totalAnimesEnBBDD > 0)
                {
                    lblBotonTexto.Text = "FIN DEL CATÁLOGO";
                    btnCargarMas.IsEnabled = false;
                    btnCargarMas.Stroke = Color.FromArgb("#555");
                    lblBotonTexto.TextColor = Color.FromArgb("#555");
                    btnCargarMas.BackgroundColor = Color.FromArgb("#2D2D2D");
                }
                else
                {
                    lblBotonTexto.Text = "MOSTRAR MÁS";
                    btnCargarMas.IsEnabled = true;
                    btnCargarMas.Stroke = Color.FromArgb("#2980B9");
                    lblBotonTexto.TextColor = Color.FromArgb("#2980B9");
                    btnCargarMas.BackgroundColor = Color.FromArgb("#1A3A52");
                }
            }
        }

        private async void OnCargarMasClicked(object sender, EventArgs e)
        {
            await CargarDatos();
        }

        private async void OnSearchPressed(object sender, EventArgs e)
        {
            await RefrescarLista();
        }

        private async void OnRecargarClicked(object sender, EventArgs e)
        {
            txtSearch.Text = "";
            await RefrescarLista();
        }

        private async Task RefrescarLista()
        {
            busquedaActual = txtSearch.Text ?? "";
            paginaActual = 1;
            totalAnimesEnBBDD = 0;
            cargando = false;

            ListaAnimes.Clear();
            await CargarDatos();
        }

        private async void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is Anime animeSeleccionado)
            {
                cvAnimes.SelectedItem = null;

                if (ApiService.Rol == "Admin")
                {
                    string accion = await DisplayActionSheet($"Gestión: {animeSeleccionado.Title}", "Cancelar", null,
                        "Ver Detalles", "Modificar Anime", "Eliminar Anime");

                    if (accion == "Eliminar Anime")
                    {
                        bool confirmar = await DisplayAlert("Confirmar Eliminación",
                            $"¿Estás seguro de que quieres eliminar '{animeSeleccionado.Title}'? Esta acción no se puede deshacer.",
                            "Sí, Eliminar", "Cancelar");

                        if (confirmar)
                        {
                            loadingOverlay.IsVisible = true;
                            bool exito = await ApiService.DeleteAnimeAsync(animeSeleccionado.MyAnimeListId);
                            loadingOverlay.IsVisible = false;

                            if (exito)
                            {
                                await DisplayAlert("Éxito", $"El anime '{animeSeleccionado.Title}' ha sido eliminado correctamente.", "OK");
                                await RefrescarLista();
                            }
                            else
                            {
                                await DisplayAlert("Error", "No se pudo eliminar el anime. Inténtalo de nuevo.", "OK");
                            }
                        }
                    }
                    else if (accion == "Modificar Anime")
                    {
                        await Navigation.PushAsync(new AnimeFormPage(animeSeleccionado), false);
                    }
                    else if (accion == "Ver Detalles")
                    {
                        await Navigation.PushAsync(new DetailPage(animeSeleccionado), false);
                    }
                }
                else
                {
                    await Navigation.PushAsync(new DetailPage(animeSeleccionado), false);
                }
            }
        }

        private async void OnAddClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new AnimeFormPage(), false);
        }

        private async void OnLogoutClicked(object sender, TappedEventArgs e)
        {
            bool respuesta = await DisplayAlert("Salir", "¿Cerrar sesión?", "Sí", "Cancelar");
            if (respuesta) await Shell.Current.GoToAsync("//LoginPage");
        }
        private async void OnInicioClicked(object sender, TappedEventArgs e)
        {
            txtSearch.Text = "";
            busquedaActual = "";
            paginaActual = 1;
            totalAnimesEnBBDD = 0;
            cargando = false;

            ListaAnimes.Clear();
            await CargarDatos();
        }

        private async void OnOtaikuClicked(object sender, TappedEventArgs e)
        {
            await Navigation.PushAsync(new ChatPage(), false);
        }
    }
}
