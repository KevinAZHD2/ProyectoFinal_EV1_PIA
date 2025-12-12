using Frontend.MAUI.Services;
using Shared.Models;

namespace Frontend.MAUI
{
    public partial class AnimeFormPage : ContentPage
    {
        private Anime _anime;
        private bool esEdicion = false;

        public AnimeFormPage(Anime anime = null)
        {
            InitializeComponent();
            _anime = anime;

            if (_anime != null)
            {
                esEdicion = true;
                lblTituloVentana.Text = "MODIFICAR ANIME";

                txtTitle.Text = _anime.Title;
                txtImage.Text = _anime.ImageUrl;
                txtScore.Text = _anime.Score.ToString();
                txtYear.Text = _anime.ReleasedYear.ToString();
                txtEpisodes.Text = _anime.Episodes.ToString();
                txtType.Text = _anime.Type;
                txtStatus.Text = _anime.Status;
                txtDesc.Text = _anime.Description;

                txtGenres.Text = _anime.Genres;
                txtStudios.Text = _anime.Studios;
                txtPremiered.Text = _anime.Premiered;
            }
            else
            {
                lblTituloVentana.Text = "NUEVO ANIME";
                _anime = new Anime();
            }
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                await DisplayAlert("Error", "El título es obligatorio", "OK");
                return;
            }

            _anime.Title = txtTitle.Text;
            _anime.ImageUrl = txtImage.Text;
            _anime.Type = txtType.Text;
            _anime.Status = txtStatus.Text;
            _anime.Description = txtDesc.Text;
            _anime.Genres = txtGenres.Text;
            _anime.Studios = txtStudios.Text;
            _anime.Premiered = txtPremiered.Text;

            if (double.TryParse(txtScore.Text, out double score)) _anime.Score = score;
            if (double.TryParse(txtYear.Text, out double year)) _anime.ReleasedYear = year;
            if (int.TryParse(txtEpisodes.Text, out int eps)) _anime.Episodes = eps;

            if (string.IsNullOrEmpty(_anime.Genres)) _anime.Genres = "Unknown";
            if (string.IsNullOrEmpty(_anime.Studios)) _anime.Studios = "Unknown";
            if (string.IsNullOrEmpty(_anime.Premiered)) _anime.Premiered = "Unknown";

            btnGuardar.IsEnabled = false;
            bool exito = false;

            if (esEdicion)
            {
                exito = await ApiService.UpdateAnimeAsync(_anime);
            }
            else
            {
                exito = await ApiService.AddAnimeAsync(_anime);
            }

            if (exito)
            {
                CatalogPage.DebeRefrescar = true;
                await DisplayAlert("Éxito", "Guardado correctamente", "OK");
                await Navigation.PopAsync(false);
            }
            else
            {
                await DisplayAlert("Error", "No se pudo guardar", "OK");
                btnGuardar.IsEnabled = true;
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync(false);
        }
    }
}