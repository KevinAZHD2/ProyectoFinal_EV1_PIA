using System.Net.Http.Headers;
using System.Net.Http.Json;
using Shared.Models;

namespace Frontend.MAUI.Services
{
    public static class ApiService
    {
        private static string BaseUrl = DeviceInfo.Platform == DevicePlatform.Android
                                        ? "https://10.0.2.2:7123"
                                        : "https://localhost:7123";

        private static readonly HttpClient client = new HttpClient(HttpsClientHandlerService.GetPlatformMessageHandler())
        {
            BaseAddress = new Uri(BaseUrl)
        };

        private const string IMAGEN_POR_DEFECTO = "https://upload.wikimedia.org/wikipedia/commons/1/14/No_Image_Available.jpg";

        public static string Token { get; private set; }
        public static string Rol { get; private set; }
        public static string Usuario { get; private set; }
        public static async Task<bool> LoginAsync(string username, string password)
        {
            try
            {
                var loginData = new UserLogin { Username = username, Password = password };
                var response = await client.PostAsJsonAsync("/api/Auth/login", loginData);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<TokenResponse>();
                    Token = result.token;
                    Rol = result.role;
                    Usuario = username;
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error Login: {ex.Message}");
            }
            return false;
        }

        public static async Task<bool> RegisterAsync(string username, string password)
        {
            try
            {
                var data = new UserLogin { Username = username, Password = password };
                var response = await client.PostAsJsonAsync("/api/Auth/register", data);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public static async Task<(List<Anime>, int)> GetAnimesAsync(int page, int limit, string search = null)
        {
            try
            {
                string url = $"/api/Animes?page={page}&limit={limit}";

                if (!string.IsNullOrWhiteSpace(search))
                {
                    url += $"&search={Uri.EscapeDataString(search)}";
                }

                var response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var resultado = await response.Content.ReadFromJsonAsync<AnimeResponse>();

                    foreach (var anime in resultado.Data)
                    {
                        if (string.IsNullOrWhiteSpace(anime.ImageUrl) ||
                            !anime.ImageUrl.StartsWith("http") ||
                            anime.ImageUrl.Length < 10)
                        {
                            anime.ImageUrl = IMAGEN_POR_DEFECTO;
                        }
                    }
                    return (resultado.Data, resultado.Total);
                }
            }
            catch { }
            return (new List<Anime>(), 0);
        }
        public static async Task<bool> AddAnimeAsync(Anime anime)
        {
            try
            {
                int idUnico = (int)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;

                if (idUnico < 0) idUnico *= -1;

                anime.MyAnimeListId = idUnico;

                var response = await client.PostAsJsonAsync("/api/Animes", anime);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"API ERROR ADD: {error}");
                }

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error Add: {ex.Message}");
                return false;
            }
        }

        public static async Task<bool> UpdateAnimeAsync(Anime anime)
        {
            try
            {
                var response = await client.PutAsJsonAsync($"/api/Animes/{anime.MyAnimeListId}", anime);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error Update: {ex.Message}");
                return false;
            }
        }

        public static async Task<bool> DeleteAnimeAsync(int id)
        {
            try
            {
                var response = await client.DeleteAsync($"/api/Animes/{id}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al eliminar anime: {ex.Message}");
                return false;
            }
        }

        #region Chat MCP

        /// <summary>
        /// Envía un mensaje al asistente de anime (otAIku) con soporte para sesión con memoria.
        /// </summary>
        public static async Task<string> ChatAsync(string message, string? sessionId = null)
        {
            try
            {
                var request = new ChatRequest { Message = message, SessionId = sessionId };
                var response = await client.PostAsJsonAsync("/api/Mcp/chat", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
                    if (result?.SessionId != null)
                    {
                        CurrentSessionId = result.SessionId;
                    }
                    return result?.Reply ?? "No se recibió respuesta.";
                }
                else
                {
                    return $"Error del servidor: {response.StatusCode}";
                }
            }
            catch (HttpRequestException ex)
            {
                return $"Error de conexión: {ex.Message}";
            }
            catch (TaskCanceledException)
            {
                return "Tiempo agotado. Intenta de nuevo.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        /// <summary>
        /// Crea una nueva sesión de chat.
        /// </summary>
        public static async Task<string> CreateChatSessionAsync()
        {
            try
            {
                var response = await client.PostAsync("/api/Mcp/session/new", null);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<SessionResponse>();
                    CurrentSessionId = result?.SessionId;
                    return result?.Message ?? "Sesión creada.";
                }
                return "Error al crear sesión.";
            }
            catch
            {
                return "Error de conexión al crear sesión.";
            }
        }

        /// <summary>
        /// Termina la sesión de chat actual.
        /// </summary>
        public static async Task EndChatSessionAsync()
        {
            if (CurrentSessionId != null)
            {
                try
                {
                    await client.DeleteAsync($"/api/Mcp/session/{CurrentSessionId}");
                }
                catch { }
                CurrentSessionId = null;
            }
        }

        // SessionId actual para mantener memoria de conversación
        public static string? CurrentSessionId { get; private set; }

        #endregion

        #region DTOs

        private class ChatRequest 
        { 
            public string Message { get; set; } = string.Empty; 
            public string? SessionId { get; set; }
        }
        private class ChatResponse 
        { 
            public bool Success { get; set; } 
            public string Reply { get; set; } = string.Empty; 
            public string? SessionId { get; set; }
        }
        private class SessionResponse
        {
            public string? SessionId { get; set; }
            public string? Message { get; set; }
        }

        private class TokenResponse { public string token { get; set; } public string role { get; set; } }
        private class AnimeResponse { public int Total { get; set; } public List<Anime> Data { get; set; } }

        #endregion
    }
}