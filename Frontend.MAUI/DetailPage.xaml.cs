using Shared.Models;

namespace Frontend.MAUI
{
    public partial class DetailPage : ContentPage
    {
        private bool _isNavigating = false;

        public DetailPage(Anime anime)
        {
            InitializeComponent();
            this.BindingContext = new AnimeDetailViewModel(anime);
        }

        private async void BtnVolver_Clicked(object sender, EventArgs e)
        {
            if (_isNavigating) return;

            _isNavigating = true;
            btnVolver.IsEnabled = false;

            try
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.GoToAsync("..");
                }
                else if (Navigation != null && Navigation.NavigationStack.Count > 1)
                {
                    await Navigation.PopAsync(true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en navegación: {ex.Message}");
            }
            finally
            {
                _isNavigating = false;
                btnVolver.IsEnabled = true;
            }
        }
    }

    public class AnimeDetailViewModel : Anime
    {
        public Color StatusColor { get; set; }
        public new string Description { get; set; }

        public AnimeDetailViewModel(Anime anime)
        {
            this.Title = anime.Title;
            this.ImageUrl = anime.ImageUrl;
            this.Score = anime.Score;
            this.Description = anime.Description;
            this.Episodes = anime.Episodes;
            this.Status = anime.Status;
            this.Type = anime.Type;
            this.ReleasedYear = anime.ReleasedYear;
            this.Genres = anime.Genres;
            this.Studios = anime.Studios;
            this.Premiered = anime.Premiered;

            if (Status == "Currently Airing") StatusColor = Colors.Green;
            else if (Status == "Not yet aired") StatusColor = Colors.Orange;
            else StatusColor = Color.FromArgb("#444");
        }
    }
}
