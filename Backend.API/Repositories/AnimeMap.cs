using CsvHelper.Configuration;
using Shared.Models;

namespace Backend.API.Repositories
{
    public class AnimeMap : ClassMap<Anime>
    {
        public AnimeMap()
        {
            // --- Mapeos Directos ---
            Map(m => m.MyAnimeListId).Name("myanimelist_id");
            Map(m => m.Title).Name("title");
            Map(m => m.Description).Name("description");
            Map(m => m.ImageUrl).Name("image");
            Map(m => m.Type).Name("Type");
            Map(m => m.Episodes).Name("Episodes");
            Map(m => m.Status).Name("Status");
            Map(m => m.Premiered).Name("Premiered");
            Map(m => m.ReleasedYear).Name("Released_Year");
            Map(m => m.Genres).Name("Genres");
            Map(m => m.Studios).Name("Studios");
            Map(m => m.Score).Name("Score");

            // --- Mapeo Especial para Popularidad (#42 -> 42) ---
            Map(m => m.Popularity).Name("Popularity").Convert(args =>
            {
                // 1. Cogemos el texto de la celda (ej: "#42")
                string text = args.Row.GetField("Popularity");

                // 2. Si está vacío, devolvemos nulo
                if (string.IsNullOrWhiteSpace(text)) return null;

                // 3. Quitamos la almohadilla '#' y las comas ',' (por si acaso es #1,000)
                string cleanText = text.Replace("#", "").Replace(",", "");

                // 4. Intentamos convertir lo que queda a número
                if (int.TryParse(cleanText, out int result))
                {
                    return result;
                }

                return null;
            });

            // --- Configuración para valores nulos/vacíos ---
            Map(m => m.Episodes).TypeConverterOption.NullValues(string.Empty, "Unknown", "N/A");
            Map(m => m.Score).TypeConverterOption.NullValues(string.Empty, "Unknown", "N/A");
            Map(m => m.ReleasedYear).TypeConverterOption.NullValues(string.Empty, "Unknown", "N/A");
        }
    }
}