using Microsoft.Extensions.Configuration;
using Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Backend.API.MCP
{
    /// <summary>
    /// Cliente MCP con DOS enrutadores:
    /// 1. Enrutador de reglas manuales (se ejecuta PRIMERO)
    /// 2. Enrutador LLM (se ejecuta si las reglas no matchean)
    /// </summary>
    public class McpChatService
    {
        private readonly IRepository<Anime> _repository;
        private readonly string _lmStudioUrl;
        private readonly string _modelName;
        private readonly List<ChatMessage> _conversationHistory = new();

        private const string SYSTEM_PROMPT = @"Eres otAIku, asistente experto en anime con acceso a una base de datos real.

REGLAS:
- Texto plano, sin emojis ni markdown
- Respuestas cortas, 1-2 oraciones
- Responde SOLO a la pregunta actual
- Recuerda el contexto pero no lo repitas
- Siempre en español

DATOS DISPONIBLES: titulo, descripcion, generos, estudio, año, score, episodios, tipo.";

        // ========================================
        // ENRUTADOR DE REGLAS MANUALES
        // Se ejecuta PRIMERO antes del LLM
        // ========================================
        private static readonly Dictionary<string[], Func<string, IRepository<Anime>, Task<string>>> REGLAS_MANUALES = new()
        {
            // Saludos
            { new[] { "hola", "hi", "hey", "buenas", "saludos" }, 
              async (msg, repo) => "Hola, soy otAIku, experto en el catálogo de Anime Manager. ¿Qué necesitas saber sobre anime?" },
            
            // Despedidas
            { new[] { "adios", "adiós", "bye", "hasta luego", "chao" }, 
              async (msg, repo) => "Hasta luego. Vuelve cuando quieras consultar sobre anime." },
            
            // Agradecimientos
            { new[] { "gracias", "thanks", "thx" }, 
              async (msg, repo) => "De nada. ¿Algo más sobre anime?" },
            
            // Ayuda
            { new[] { "ayuda", "help", "que puedes hacer", "qué puedes hacer" }, 
              async (msg, repo) => "Puedo buscar animes por título, género, año o estudio. También puedo darte el top de mejor puntuados, detalles de un anime específico y estadísticas del catálogo." },
            
            // Cuántos animes hay
            { new[] { "cuantos animes", "cuántos animes", "total animes", "cantidad animes" }, 
              async (msg, repo) => {
                  var todos = await repo.GetAllAsync();
                  return $"El catálogo tiene {todos.Count} animes.";
              }},
            
            // Top animes (regla directa)
            { new[] { "mejores animes", "top animes", "mejor anime", "mejor puntuado" }, 
              async (msg, repo) => {
                  var todos = await repo.GetAllAsync();
                  var top = todos.OrderByDescending(a => a.Score).Take(5);
                  return "Los mejores animes son: " + string.Join(", ", top.Select(a => $"{a.Title} ({a.Score})"));
              }},
            
            // Géneros disponibles
            { new[] { "generos disponibles", "géneros disponibles", "que generos hay", "qué géneros hay", "lista de generos" }, 
              async (msg, repo) => "Los géneros principales son: Action, Adventure, Comedy, Drama, Fantasy, Romance, Sci-Fi, Slice of Life, Horror, Mystery, Thriller, Sports, Music, Mecha." },
            
            // Información sobre el bot
            { new[] { "quien eres", "quién eres", "que eres", "qué eres", "como te llamas", "cómo te llamas" }, 
              async (msg, repo) => "Soy otAIku, un asistente experto en anime creado para ayudarte a explorar el catálogo de Anime Manager." },
        };

        public McpChatService(IRepository<Anime> repository, IConfiguration? configuration = null)
        {
            _repository = repository;
            _lmStudioUrl = configuration?["LmStudio:Url"] ?? "http://127.0.0.1:1234/v1/chat/completions";
            _modelName = configuration?["LmStudio:Model"] ?? "llama-3.2-3b-instruct";
            AnimeTools.SetRepository(repository);
        }

        public async Task<string> ProcessMessageAsync(string userMessage, CancellationToken ct = default)
        {
            try
            {
                _conversationHistory.Add(new ChatMessage { Role = "user", Content = userMessage });

                string response;

                // ========================================
                // PASO 1: Enrutador de reglas manuales (PRIMERO)
                // ========================================
                var reglaResponse = await EjecutarEnrutadorReglas(userMessage);
                if (reglaResponse != null)
                {
                    Console.WriteLine("[MCP] Enrutador REGLAS: Match encontrado");
                    response = reglaResponse;
                }
                else
                {
                    // ========================================
                    // PASO 2: Enrutador LLM (si no hay regla)
                    // ========================================
                    Console.WriteLine("[MCP] Enrutador LLM: Procesando con IA");
                    var toolCall = await DetermineToolCallAsync(userMessage, ct);

                    if (toolCall != null)
                    {
                        var toolResult = await ExecuteToolAsync(toolCall.Value.name, toolCall.Value.arguments);
                        response = await GenerateResponseAsync(userMessage, toolResult, ct);
                    }
                    else
                    {
                        response = await GenerateConversationalAsync(ct);
                    }
                }

                response = CleanResponse(response);
                _conversationHistory.Add(new ChatMessage { Role = "assistant", Content = response });
                return response;
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        /// <summary>
        /// Enrutador de reglas manuales.
        /// Busca coincidencias con patrones predefinidos.
        /// Retorna null si no hay match (para pasar al LLM).
        /// </summary>
        private async Task<string?> EjecutarEnrutadorReglas(string mensaje)
        {
            var mensajeLower = mensaje.ToLower().Trim();

            foreach (var regla in REGLAS_MANUALES)
            {
                foreach (var patron in regla.Key)
                {
                    if (mensajeLower.Contains(patron))
                    {
                        return await regla.Value(mensaje, _repository);
                    }
                }
            }

            return null; // No hay match, pasar al LLM
        }

        public void ClearHistory() => _conversationHistory.Clear();

        private async Task<(string name, Dictionary<string, object> arguments)?> DetermineToolCallAsync(string userMessage, CancellationToken ct)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

            var routerPrompt = @"Eres un router. Analiza el mensaje y responde SOLO JSON indicando la herramienta.

HERRAMIENTAS DISPONIBLES:
1. ObtenerEstadisticas() - estadisticas, conteo total
2. BuscarAnimePorTitulo(titulo) - buscar por nombre
3. BuscarAnimePorGenero(genero) - buscar por genero (Action, Comedy, Romance, Drama, Fantasy, Sci-Fi, etc)
4. BuscarAnimePorAnio(anio) - buscar por año
5. ObtenerTopAnimes(cantidad) - mejores animes, top, ranking
6. ObtenerDetalleAnime(animeId) - detalles de un anime por ID
7. BuscarAnimePorEstudio(estudio) - buscar por estudio (Madhouse, Bones, etc)
8. RecomendarAnimesSimilares(animeId) - recomendar parecidos
9. BuscarAnimePorTipo(tipo) - buscar por tipo (TV, Movie, OVA)
10. ObtenerListaGeneros() - lista de generos

EJEMPLOS:
- 'busca Naruto' -> {""name"":""BuscarAnimePorTitulo"",""arguments"":{""titulo"":""Naruto""}}
- 'animes de accion' -> {""name"":""BuscarAnimePorGenero"",""arguments"":{""genero"":""Action""}}
- 'animes del 2020' -> {""name"":""BuscarAnimePorAnio"",""arguments"":{""anio"":2020}}
- 'top 10' -> {""name"":""ObtenerTopAnimes"",""arguments"":{""cantidad"":10}}
- 'de que va One Piece' -> {""name"":""BuscarAnimePorTitulo"",""arguments"":{""titulo"":""One Piece""}}

Si es saludo o conversacion general: {""name"":""NINGUNA"",""arguments"":{}}

RESPONDE SOLO JSON:";

            var contextMessages = new List<object> { new { role = "system", content = routerPrompt } };
            var recentContext = _conversationHistory.TakeLast(4);
            foreach (var msg in recentContext)
            {
                contextMessages.Add(new { role = msg.Role, content = msg.Content });
            }

            var body = new { model = _modelName, temperature = 0, max_tokens = 100, messages = contextMessages };
            var reqJson = JsonSerializer.Serialize(body);
            
            using var response = await http.PostAsync(_lmStudioUrl, new StringContent(reqJson, Encoding.UTF8, "application/json"), ct);
            if (!response.IsSuccessStatusCode) return null;

            var txt = await response.Content.ReadAsStringAsync(ct);

            try
            {
                using var doc = JsonDocument.Parse(txt);
                var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                if (string.IsNullOrWhiteSpace(content)) return null;

                var jsonMatch = Regex.Match(content, @"\{[\s\S]*\}");
                if (!jsonMatch.Success) return null;

                using var toolDoc = JsonDocument.Parse(jsonMatch.Value);
                var name = toolDoc.RootElement.GetProperty("name").GetString();
                
                if (name == "NINGUNA" || string.IsNullOrEmpty(name)) return null;

                var argsDict = new Dictionary<string, object>();
                if (toolDoc.RootElement.TryGetProperty("arguments", out var argsElement))
                {
                    foreach (var prop in argsElement.EnumerateObject())
                    {
                        argsDict[prop.Name] = prop.Value.ValueKind switch
                        {
                            JsonValueKind.Number => prop.Value.TryGetInt32(out var i) ? i : prop.Value.GetDouble(),
                            JsonValueKind.String => prop.Value.GetString()!,
                            _ => prop.Value.ToString()
                        };
                    }
                }
                return (name!, argsDict);
            }
            catch { return null; }
        }

        private async Task<string> ExecuteToolAsync(string toolName, Dictionary<string, object> args)
        {
            try
            {
                return toolName switch
                {
                    "BuscarAnimePorTitulo" => await AnimeTools.BuscarAnimePorTitulo(args.GetValueOrDefault("titulo")?.ToString() ?? ""),
                    "BuscarAnimePorGenero" => await AnimeTools.BuscarAnimePorGenero(args.GetValueOrDefault("genero")?.ToString() ?? ""),
                    "BuscarAnimePorAnio" => await AnimeTools.BuscarAnimePorAnio(Convert.ToInt32(args.GetValueOrDefault("anio", 2020))),
                    "ObtenerTopAnimes" => await AnimeTools.ObtenerTopAnimes(Convert.ToInt32(args.GetValueOrDefault("cantidad", 5))),
                    "ObtenerDetalleAnime" => await AnimeTools.ObtenerDetalleAnime(Convert.ToInt32(args.GetValueOrDefault("animeId", 0))),
                    "BuscarAnimePorEstudio" => await AnimeTools.BuscarAnimePorEstudio(args.GetValueOrDefault("estudio")?.ToString() ?? ""),
                    "ObtenerEstadisticas" => await AnimeTools.ObtenerEstadisticas(),
                    "RecomendarAnimesSimilares" => await AnimeTools.RecomendarAnimesSimilares(Convert.ToInt32(args.GetValueOrDefault("animeId", 0))),
                    "BuscarAnimePorEstado" => await AnimeTools.BuscarAnimePorEstado(args.GetValueOrDefault("estado")?.ToString() ?? ""),
                    "BuscarAnimePorTipo" => await AnimeTools.BuscarAnimePorTipo(args.GetValueOrDefault("tipo")?.ToString() ?? ""),
                    "ObtenerListaGeneros" => AnimeResources.ObtenerListaGeneros(),
                    "ObtenerInfoEstudios" => AnimeResources.ObtenerInfoEstudios(),
                    _ => $"Herramienta no encontrada: {toolName}"
                };
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        private async Task<string> GenerateResponseAsync(string userMessage, string toolResult, CancellationToken ct)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

            var messages = new List<object> { new { role = "system", content = SYSTEM_PROMPT } };
            foreach (var msg in _conversationHistory.TakeLast(4))
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }
            messages.Add(new { role = "assistant", content = $"[Consulté la base de datos]\n{toolResult}" });
            messages.Add(new { role = "user", content = "Responde brevemente a mi pregunta basándote en esos datos." });

            var body = new { model = _modelName, temperature = 0.3, max_tokens = 150, messages };
            var reqJson = JsonSerializer.Serialize(body);
            
            using var response = await http.PostAsync(_lmStudioUrl, new StringContent(reqJson, Encoding.UTF8, "application/json"), ct);
            if (!response.IsSuccessStatusCode) return SimplifyResult(toolResult);

            var txt = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var doc = JsonDocument.Parse(txt);
                return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? SimplifyResult(toolResult);
            }
            catch { return SimplifyResult(toolResult); }
        }

        private async Task<string> GenerateConversationalAsync(CancellationToken ct)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

            var messages = new List<object> { new { role = "system", content = SYSTEM_PROMPT } };
            foreach (var msg in _conversationHistory.TakeLast(6))
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }

            var body = new { model = _modelName, temperature = 0.5, max_tokens = 100, messages };
            var reqJson = JsonSerializer.Serialize(body);
            
            using var response = await http.PostAsync(_lmStudioUrl, new StringContent(reqJson, Encoding.UTF8, "application/json"), ct);
            if (!response.IsSuccessStatusCode) return "No puedo conectar con el modelo.";

            var txt = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var doc = JsonDocument.Parse(txt);
                return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "No pude responder.";
            }
            catch { return "Error procesando respuesta."; }
        }

        private string SimplifyResult(string result)
        {
            var lines = result.Split('\n');
            return lines.Length > 6 ? string.Join("\n", lines.Take(6)) + "\n..." : result;
        }

        private string CleanResponse(string response)
        {
            if (string.IsNullOrEmpty(response)) return response;
            try
            {
                var sb = new StringBuilder();
                foreach (char c in response)
                {
                    if (c >= 0x2600 && c <= 0x27BF) continue;
                    if (c >= 0x2300 && c <= 0x23FF) continue;
                    if (c >= 0x2B50 && c <= 0x2B55) continue;
                    sb.Append(c);
                }
                response = sb.ToString();
                response = Regex.Replace(response, @"[\uD800-\uDBFF][\uDC00-\uDFFF]", "");
                response = Regex.Replace(response, @"\*\*(.+?)\*\*", "$1");
                response = Regex.Replace(response, @"\*(.+?)\*", "$1");
                response = Regex.Replace(response, @"__(.+?)__", "$1");
                response = Regex.Replace(response, @"_(.+?)_", "$1");
                response = Regex.Replace(response, @"^#+\s*", "", RegexOptions.Multiline);
                return response.Trim();
            }
            catch { return response.Trim(); }
        }

        private class ChatMessage
        {
            public string Role { get; set; } = "";
            public string Content { get; set; } = "";
        }
    }
}
