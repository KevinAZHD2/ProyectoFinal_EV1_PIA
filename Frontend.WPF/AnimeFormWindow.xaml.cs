using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Frontend.WPF.Services;
using Shared.Models;

namespace Frontend.WPF
{
    public partial class AnimeFormWindow : Window
    {
        private Anime animeActual;
        private bool esNuevo;

        public AnimeFormWindow(Anime anime = null)
        {
            InitializeComponent();
            if (anime == null)
            {
                esNuevo = true;
                animeActual = new Anime();
                txtId.Text = "NUEVO";
            }
            else
            {
                esNuevo = false;
                animeActual = anime;
                CargarDatos();
            }
        }

        private void CargarDatos()
        {
            txtId.Text = animeActual.MyAnimeListId.ToString();
            txtTitulo.Text = animeActual.Title;
            txtImagen.Text = animeActual.ImageUrl;
            txtDesc.Text = animeActual.Description;
            txtTipo.Text = animeActual.Type;
            txtEstado.Text = animeActual.Status;
            txtYear.Text = animeActual.ReleasedYear?.ToString() ?? "";
            txtEpisodios.Text = animeActual.Episodes?.ToString() ?? "";
            txtScore.Text = animeActual.Score?.ToString() ?? "";
            txtPremiered.Text = animeActual.Premiered;
            txtGeneros.Text = animeActual.Genres;
            txtStudios.Text = animeActual.Studios;
            txtPopularidad.Text = animeActual.Popularity?.ToString() ?? "";
        }

        private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            // Validar campos
            var errores = ValidarCampos();
            if (errores.Count > 0)
            {
                MessageBox.Show(
                    "Por favor corrige los siguientes errores:\n\n" + string.Join("\n", errores),
                    "Errores de Validación",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Asignar valores validados
            animeActual.Title = txtTitulo.Text.Trim();
            animeActual.ImageUrl = txtImagen.Text.Trim();
            animeActual.Description = txtDesc.Text.Trim();
            animeActual.Type = txtTipo.Text.Trim();
            animeActual.Status = txtEstado.Text.Trim();
            animeActual.Premiered = txtPremiered.Text.Trim();
            animeActual.Genres = txtGeneros.Text.Trim();
            animeActual.Studios = txtStudios.Text.Trim();

            // Campos numéricos (ya validados)
            if (double.TryParse(txtYear.Text, out double y)) animeActual.ReleasedYear = y;
            if (double.TryParse(txtEpisodios.Text, out double ep)) animeActual.Episodes = ep;
            if (double.TryParse(txtScore.Text, out double sc)) animeActual.Score = sc;
            if (int.TryParse(txtPopularidad.Text, out int pop)) animeActual.Popularity = pop;

            bool exito;
            if (esNuevo)
            {
                int idUnico = (int)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;
                if (idUnico < 0) idUnico *= -1;
                animeActual.MyAnimeListId = idUnico;
                exito = await ApiService.CreateAnimeAsync(animeActual);
            }
            else
            {
                exito = await ApiService.UpdateAnimeAsync(animeActual);
            }

            if (exito)
            {
                MessageBox.Show("Datos guardados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            else
            {
                MessageBox.Show("Error al guardar en la API.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Valida todos los campos del formulario y devuelve una lista de errores.
        /// </summary>
        private List<string> ValidarCampos()
        {
            var errores = new List<string>();

            // Título (obligatorio)
            if (string.IsNullOrWhiteSpace(txtTitulo.Text))
            {
                errores.Add("• El título es obligatorio.");
                MarcarError(txtTitulo, true);
            }
            else
            {
                MarcarError(txtTitulo, false);
            }

            // Año (debe ser número positivo entre 1900 y año actual+5)
            if (!string.IsNullOrWhiteSpace(txtYear.Text))
            {
                if (!double.TryParse(txtYear.Text, out double year))
                {
                    errores.Add("• El año debe ser un número válido.");
                    MarcarError(txtYear, true);
                }
                else if (year < 1900 || year > DateTime.Now.Year + 5)
                {
                    errores.Add($"• El año debe estar entre 1900 y {DateTime.Now.Year + 5}.");
                    MarcarError(txtYear, true);
                }
                else
                {
                    MarcarError(txtYear, false);
                }
            }
            else
            {
                MarcarError(txtYear, false);
            }

            // Episodios (debe ser número positivo)
            if (!string.IsNullOrWhiteSpace(txtEpisodios.Text))
            {
                if (!double.TryParse(txtEpisodios.Text, out double eps))
                {
                    errores.Add("• Los episodios deben ser un número válido.");
                    MarcarError(txtEpisodios, true);
                }
                else if (eps < 0)
                {
                    errores.Add("• Los episodios no pueden ser negativos.");
                    MarcarError(txtEpisodios, true);
                }
                else
                {
                    MarcarError(txtEpisodios, false);
                }
            }
            else
            {
                MarcarError(txtEpisodios, false);
            }

            // Score (debe ser número entre 0 y 10)
            if (!string.IsNullOrWhiteSpace(txtScore.Text))
            {
                if (!double.TryParse(txtScore.Text, out double score))
                {
                    errores.Add("• La puntuación debe ser un número válido.");
                    MarcarError(txtScore, true);
                }
                else if (score < 0 || score > 10)
                {
                    errores.Add("• La puntuación debe estar entre 0 y 10.");
                    MarcarError(txtScore, true);
                }
                else
                {
                    MarcarError(txtScore, false);
                }
            }
            else
            {
                MarcarError(txtScore, false);
            }

            // Popularidad (debe ser número entero positivo)
            if (!string.IsNullOrWhiteSpace(txtPopularidad.Text))
            {
                if (!int.TryParse(txtPopularidad.Text, out int pop))
                {
                    errores.Add("• La popularidad debe ser un número entero.");
                    MarcarError(txtPopularidad, true);
                }
                else if (pop < 0)
                {
                    errores.Add("• La popularidad no puede ser negativa.");
                    MarcarError(txtPopularidad, true);
                }
                else
                {
                    MarcarError(txtPopularidad, false);
                }
            }
            else
            {
                MarcarError(txtPopularidad, false);
            }

            // Tipo (validar valores comunes)
            if (!string.IsNullOrWhiteSpace(txtTipo.Text))
            {
                var tiposValidos = new[] { "TV", "Movie", "OVA", "ONA", "Special", "Music" };
                var tipoIngresado = txtTipo.Text.Trim();
                bool tipoValido = false;
                foreach (var t in tiposValidos)
                {
                    if (t.Equals(tipoIngresado, StringComparison.OrdinalIgnoreCase))
                    {
                        tipoValido = true;
                        break;
                    }
                }
                if (!tipoValido)
                {
                    errores.Add("• Tipo no reconocido. Valores válidos: TV, Movie, OVA, ONA, Special, Music.");
                    MarcarError(txtTipo, true);
                }
                else
                {
                    MarcarError(txtTipo, false);
                }
            }
            else
            {
                MarcarError(txtTipo, false);
            }

            return errores;
        }

        /// <summary>
        /// Marca un TextBox con borde rojo si hay error o lo restaura.
        /// </summary>
        private void MarcarError(TextBox textBox, bool esError)
        {
            if (esError)
            {
                textBox.BorderBrush = new SolidColorBrush(Color.FromRgb(231, 76, 60)); // Rojo
                textBox.BorderThickness = new Thickness(2);
            }
            else
            {
                textBox.BorderBrush = new SolidColorBrush(Color.FromRgb(85, 85, 85)); // Normal
                textBox.BorderThickness = new Thickness(1);
            }
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}