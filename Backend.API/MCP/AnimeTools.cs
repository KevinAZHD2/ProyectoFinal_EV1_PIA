using ModelContextProtocol.Server;
using Shared.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace Backend.API.MCP
{
    /// <summary>
    /// Herramientas MCP especializadas en búsqueda y consulta de anime.
    /// Respuestas en texto plano, sin emojis ni formato markdown.
    /// </summary>
    [McpServerToolType]
    public class AnimeTools
    {
        private static IRepository<Anime>? _repository;
        
        public static void SetRepository(IRepository<Anime> repo)
        {
            _repository = repo;
        }

        [McpServerTool, Description("Busca animes por titulo. Retorna lista de resultados.")]
        public static async Task<string> BuscarAnimePorTitulo(string titulo)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => 
                a.Title != null && a.Title.Contains(titulo, StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} ({a.ReleasedYear}) Score:{a.Score} Generos:{a.Genres}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes con titulo '{titulo}'.";
            
            return $"Encontrados {encontrados.Count} animes:\n" + string.Join("\n", encontrados);
        }

        [McpServerTool, Description("Busca animes por genero (Action, Comedy, Romance, Drama, etc).")]
        public static async Task<string> BuscarAnimePorGenero(string genero)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => 
                a.Genres != null && a.Genres.Contains(genero, StringComparison.OrdinalIgnoreCase))
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} ({a.ReleasedYear}) Score:{a.Score}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes con genero '{genero}'.";
            
            return $"Animes de genero '{genero}':\n" + string.Join("\n", encontrados);
        }

        [McpServerTool, Description("Busca animes por año de lanzamiento.")]
        public static async Task<string> BuscarAnimePorAnio(int anio)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => a.ReleasedYear.HasValue && (int)a.ReleasedYear.Value == anio)
                .OrderByDescending(a => a.Score ?? 0)
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} Score:{a.Score} Generos:{a.Genres}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes del año {anio}.";
            
            return $"Animes del año {anio}:\n" + string.Join("\n", encontrados);
        }

        [McpServerTool, Description("Obtiene los animes con mejor puntuacion (top N).")]
        public static async Task<string> ObtenerTopAnimes(int cantidad = 10)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var top = todos.Where(a => a.Score.HasValue)
                .OrderByDescending(a => a.Score)
                .Take(cantidad)
                .Select((a, index) => $"#{index + 1} {a.Title} - Score:{a.Score} ({a.ReleasedYear}) {a.Genres}")
                .ToList();
            
            return $"Top {cantidad} animes:\n" + string.Join("\n", top);
        }

        [McpServerTool, Description("Obtiene informacion detallada de un anime por su ID.")]
        public static async Task<string> ObtenerDetalleAnime(int animeId)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var anime = await _repository.GetByIdAsync(animeId);
            
            if (anime == null)
                return $"No se encontro anime con ID {animeId}.";
            
            return $@"ANIME ID:{anime.MyAnimeListId}
Titulo: {anime.Title}
Tipo: {anime.Type}
Episodios: {anime.Episodes ?? 0}
Año: {anime.ReleasedYear}
Temporada: {anime.Premiered}
Estado: {anime.Status}
Score: {anime.Score}
Popularidad: #{anime.Popularity}
Generos: {anime.Genres}
Estudio: {anime.Studios}
Descripcion: {anime.Description}";
        }

        [McpServerTool, Description("Busca animes por estudio de animacion (Madhouse, Bones, Ufotable, etc).")]
        public static async Task<string> BuscarAnimePorEstudio(string estudio)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => 
                a.Studios != null && a.Studios.Contains(estudio, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.Score ?? 0)
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} ({a.ReleasedYear}) Score:{a.Score}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes del estudio '{estudio}'.";
            
            return $"Animes del estudio '{estudio}':\n" + string.Join("\n", encontrados);
        }

        [McpServerTool, Description("Obtiene estadisticas generales del catalogo de anime.")]
        public static async Task<string> ObtenerEstadisticas()
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var total = todos.Count;
            var promedioScore = todos.Where(a => a.Score.HasValue).Average(a => a.Score ?? 0);
            var anioMin = todos.Where(a => a.ReleasedYear.HasValue).Min(a => a.ReleasedYear ?? 0);
            var anioMax = todos.Where(a => a.ReleasedYear.HasValue).Max(a => a.ReleasedYear ?? 0);
            
            var generos = todos.Where(a => !string.IsNullOrEmpty(a.Genres))
                .SelectMany(a => a.Genres!.Split(',', StringSplitOptions.TrimEntries))
                .GroupBy(g => g)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => $"{g.Key}: {g.Count()}")
                .ToList();

            return $@"ESTADISTICAS DEL CATALOGO
Total animes: {total}
Puntuacion promedio: {promedioScore:F2}
Rango de años: {anioMin} - {anioMax}
Generos mas populares: {string.Join(", ", generos)}";
        }

        [McpServerTool, Description("Recomienda animes similares a uno dado, basandose en generos.")]
        public static async Task<string> RecomendarAnimesSimilares(int animeId)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var anime = await _repository.GetByIdAsync(animeId);
            if (anime == null)
                return $"No se encontro anime con ID {animeId}.";
            
            if (string.IsNullOrEmpty(anime.Genres))
                return $"El anime '{anime.Title}' no tiene generos para buscar similares.";
            
            var generosPrincipal = anime.Genres.Split(',', StringSplitOptions.TrimEntries);
            
            var todos = await _repository.GetAllAsync();
            var similares = todos
                .Where(a => a.MyAnimeListId != animeId && a.Genres != null)
                .Select(a => new {
                    Anime = a,
                    Match = generosPrincipal.Count(g => a.Genres!.Contains(g, StringComparison.OrdinalIgnoreCase))
                })
                .Where(x => x.Match > 0)
                .OrderByDescending(x => x.Match)
                .ThenByDescending(x => x.Anime.Score ?? 0)
                .Take(5)
                .Select(x => $"ID:{x.Anime.MyAnimeListId} - {x.Anime.Title} Score:{x.Anime.Score} ({x.Match} generos en comun)")
                .ToList();
            
            if (similares.Count == 0)
                return $"No se encontraron animes similares a '{anime.Title}'.";
            
            return $"Animes similares a '{anime.Title}':\n" + string.Join("\n", similares);
        }

        [McpServerTool, Description("Busca animes por estado: Finished Airing, Currently Airing, Not yet aired.")]
        public static async Task<string> BuscarAnimePorEstado(string estado)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => 
                a.Status != null && a.Status.Contains(estado, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.Score ?? 0)
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} ({a.ReleasedYear}) Score:{a.Score}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes con estado '{estado}'.";
            
            return $"Animes con estado '{estado}':\n" + string.Join("\n", encontrados);
        }

        [McpServerTool, Description("Busca animes por tipo: TV, Movie, OVA, ONA, Special, Music.")]
        public static async Task<string> BuscarAnimePorTipo(string tipo)
        {
            if (_repository == null) return "Error: Repositorio no inicializado.";
            
            var todos = await _repository.GetAllAsync();
            var encontrados = todos.Where(a => 
                a.Type != null && a.Type.Equals(tipo, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.Score ?? 0)
                .Take(10)
                .Select(a => $"ID:{a.MyAnimeListId} - {a.Title} ({a.ReleasedYear}) Score:{a.Score}")
                .ToList();
            
            if (encontrados.Count == 0)
                return $"No se encontraron animes de tipo '{tipo}'.";
            
            return $"Animes de tipo '{tipo}':\n" + string.Join("\n", encontrados);
        }
    }
}
