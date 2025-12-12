using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Shared.Models;

namespace Frontend.WPF.Services
{
    public static class ApiService
    {
        private static readonly string BaseUrl = "https://localhost:7123";
        private static readonly HttpClient client = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        private const string IMAGEN_POR_DEFECTO = "https://upload.wikimedia.org/wikipedia/commons/1/14/No_Image_Available.jpg";

        public static string Token { get; private set; }
        public static string Rol { get; private set; }
        public static string Usuario { get; private set; }

        #region Autenticación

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
            catch { }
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

        #endregion

        #region Animes CRUD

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
                        if (string.IsNullOrWhiteSpace(anime.ImageUrl) || !Uri.IsWellFormedUriString(anime.ImageUrl, UriKind.Absolute))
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

        public static async Task<bool> DeleteAnimeAsync(int id)
        {
            var response = await client.DeleteAsync($"/api/Animes/{id}");
            return response.IsSuccessStatusCode;
        }

        public static async Task<bool> CreateAnimeAsync(Anime anime)
        {
            var response = await client.PostAsJsonAsync("/api/Animes", anime);
            return response.IsSuccessStatusCode;
        }

        public static async Task<bool> UpdateAnimeAsync(Anime anime)
        {
            var response = await client.PutAsJsonAsync($"/api/Animes/{anime.MyAnimeListId}", anime);
            return response.IsSuccessStatusCode;
        }

        #endregion

        #region Persistencia (MySQL / Memoria)

        /// <summary>
        /// Obtiene el tipo de almacenamiento actual (MySQL o Memory).
        /// </summary>
        public static async Task<string> GetStorageTypeAsync()
        {
            try
            {
                var response = await client.GetAsync("/api/Storage/type");
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<StorageTypeResponse>();
                    return result?.Type ?? "MySQL";
                }
            }
            catch { }
            return "MySQL";
        }

        /// <summary>
        /// Cambia el tipo de almacenamiento (MySQL o Memoria).
        /// </summary>
        public static async Task<bool> SetStorageTypeAsync(bool useMySQL)
        {
            try
            {
                var request = new { UseMySQL = useMySQL };
                var response = await client.PostAsJsonAsync("/api/Storage/switch", request);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        /// <summary>
        /// Importa los datos del CSV a MySQL.
        /// </summary>
        public static async Task<(bool success, int count)> ImportToMySQLAsync()
        {
            try
            {
                var response = await client.PostAsync("/api/Storage/import-to-mysql", null);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ImportResponse>();
                    return (true, result?.ImportedCount ?? 0);
                }
            }
            catch { }
            return (false, 0);
        }

        /// <summary>
        /// Importa/recarga los datos del CSV a Memoria.
        /// </summary>
        public static async Task<(bool success, int count)> ImportToMemoryAsync()
        {
            try
            {
                var response = await client.PostAsync("/api/Storage/import-to-memory", null);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ImportResponse>();
                    return (true, result?.LoadedCount ?? 0);
                }
            }
            catch { }
            return (false, 0);
        }

        private class StorageTypeResponse { public string? Type { get; set; } }
        private class ImportResponse { public int ImportedCount { get; set; } public int LoadedCount { get; set; } }

        #endregion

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
                    return result?.Reply ?? "No se recibio respuesta.";
                }
                else
                {
                    return $"Error del servidor: {response.StatusCode}";
                }
            }
            catch (HttpRequestException ex)
            {
                return $"Error de conexion: {ex.Message}";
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
                    return result?.Message ?? "Sesion creada.";
                }
                return "Error al crear sesion.";
            }
            catch
            {
                return "Error de conexion al crear sesion.";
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