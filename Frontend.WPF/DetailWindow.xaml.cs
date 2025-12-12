using System;
using System.Windows;
using System.Windows.Media.Imaging;
using Shared.Models;

namespace Frontend.WPF
{
    public partial class DetailWindow : Window
    {
        public DetailWindow(Anime anime)
        {
            InitializeComponent();
            CargarDatos(anime);
        }

        private void CargarDatos(Anime anime)
        {
            this.Title = $"Detalles: {anime.Title}";
            lblTitulo.Text = anime.Title;
            lblScore.Text = $"⭐ {anime.Score}";
            lblType.Text = anime.Type;
            lblYear.Text = anime.ReleasedYear.ToString();
            lblEpisodios.Text = $"{anime.Episodes} eps";
            lblStudio.Text = anime.Studios;
            lblGenres.Text = anime.Genres;
            txtDesc.Text = anime.Description;

            try
            {
                if (!string.IsNullOrEmpty(anime.ImageUrl))
                {
                    imgPortada.Source = new BitmapImage(new Uri(anime.ImageUrl));
                }
            }
            catch { }
        }
    }
}