using ModelContextProtocol.Server;
using Shared.Models;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Backend.API.MCP
{
    /// <summary>
    /// Resources MCP que exponen información contextual sobre anime.
    /// Respuestas en texto plano sin emojis.
    /// </summary>
    [McpServerToolType]
    public static class AnimeResources
    {
        [McpServerTool, Description("Obtiene el esquema del modelo Anime con descripcion de cada atributo.")]
        public static string ObtenerEsquemaAnime()
        {
            return @"ESQUEMA DEL MODELO ANIME

Atributos disponibles:
- MyAnimeListId (int): ID unico del anime
- Title (string): Titulo del anime
- Description (string): Sinopsis de la historia
- ImageUrl (string): URL de la portada
- Type (string): TV, Movie, OVA, ONA, Special, Music
- Episodes (double): Numero de episodios
- Status (string): Finished Airing, Currently Airing, Not yet aired
- Premiered (string): Temporada y año (ej: Spring 2020)
- ReleasedYear (double): Año de lanzamiento
- Genres (string): Lista de generos separados por coma
- Studios (string): Estudios de animacion
- Score (double): Puntuacion 0-10
- Popularity (int): Ranking de popularidad

Consejos de busqueda:
- Busca por titulo parcial
- Generos: Action, Adventure, Comedy, Drama, Fantasy, Romance, Sci-Fi
- Estudios: Madhouse, Bones, Ufotable, Kyoto Animation, MAPPA
- Tipos: TV, Movie, OVA, ONA, Special";
        }

        [McpServerTool, Description("Lista de generos de anime disponibles.")]
        public static string ObtenerListaGeneros()
        {
            return @"GENEROS DE ANIME

Principales:
Action, Adventure, Comedy, Drama, Fantasy, Romance, Sci-Fi, Slice of Life, Horror, Mystery, Thriller

Demograficos:
Shounen (jovenes), Shoujo (jovenes mujeres), Seinen (adultos), Josei (mujeres adultas), Kids

Tematicos:
Sports, Music, Mecha, Military, School, Supernatural, Psychological, Historical

Para buscar usa: BuscarAnimePorGenero con el nombre del genero en ingles.";
        }

        [McpServerTool, Description("Informacion sobre estudios de animacion.")]
        public static string ObtenerInfoEstudios()
        {
            return @"ESTUDIOS DE ANIMACION

Top tier:
- Studio Ghibli: Spirited Away, My Neighbor Totoro
- Madhouse: Death Note, One Punch Man S1
- Bones: My Hero Academia, Mob Psycho 100
- Ufotable: Demon Slayer, Fate
- Kyoto Animation: Violet Evergarden, K-On

Destacados:
- A-1 Pictures: Sword Art Online, Your Lie in April  
- Production I.G: Attack on Titan, Ghost in the Shell
- WIT Studio: Attack on Titan S1-3, Vinland Saga S1
- MAPPA: Jujutsu Kaisen, Attack on Titan Final
- Trigger: Kill la Kill, Gurren Lagann

Clasicos:
- Toei Animation: Dragon Ball, One Piece
- Sunrise: Gundam
- Pierrot: Naruto, Bleach

Para buscar usa: BuscarAnimePorEstudio con el nombre del estudio.";
        }
    }
}
