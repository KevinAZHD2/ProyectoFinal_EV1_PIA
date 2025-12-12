using Backend.API.MCP;
using Backend.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Shared.Models;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Backend.API.Controllers
{
    /// <summary>
    /// Controlador MCP para el chat con IA experta en anime.
    /// Mantiene sesiones de chat con memoria por cada usuario/sesión.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly RepositoryManager _repoManager;
        private readonly IConfiguration _configuration;
        
        // Diccionario estático para mantener sesiones de chat por sessionId
        private static readonly ConcurrentDictionary<string, McpChatService> _sessions = new();

        public McpController(RepositoryManager repoManager, IConfiguration configuration)
        {
            _repoManager = repoManager;
            _configuration = configuration;
        }

        // Obtiene el repositorio activo
        private IRepository<Anime> Repository => _repoManager.GetActiveRepository();

        /// <summary>
        /// Crea una nueva sesión de chat y devuelve su ID.
        /// POST api/Mcp/session/new
        /// </summary>
        [HttpPost("session/new")]
        public ActionResult<SessionResponse> CreateSession()
        {
            var sessionId = Guid.NewGuid().ToString();
            var service = new McpChatService(Repository, _configuration);
            _sessions[sessionId] = service;

            return Ok(new SessionResponse
            {
                SessionId = sessionId,
                Message = "Hola soy otAIku, experto en el catálogo de Anime Manager, ¿qué necesitas?"
            });
        }

        /// <summary>
        /// Endpoint principal para el chat con memoria de conversación.
        /// POST api/Mcp/chat
        /// </summary>
        [HttpPost("chat")]
        public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request?.Message))
            {
                return BadRequest(new ChatResponse 
                { 
                    Success = false, 
                    Reply = "El mensaje no puede estar vacio." 
                });
            }

            try
            {
                // Obtener o crear sesión
                var sessionId = request.SessionId ?? "default";
                
                if (!_sessions.TryGetValue(sessionId, out var service))
                {
                    // Si no existe la sesión, crear una nueva con el repo activo
                    service = new McpChatService(Repository, _configuration);
                    _sessions[sessionId] = service;
                }

                var response = await service.ProcessMessageAsync(request.Message, ct);
                
                return Ok(new ChatResponse
                {
                    Success = true,
                    Reply = response,
                    SessionId = sessionId
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(408, new ChatResponse
                {
                    Success = false,
                    Reply = "La solicitud tardo demasiado. Intenta de nuevo."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ChatResponse
                {
                    Success = false,
                    Reply = $"Error: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Elimina una sesión de chat (limpia la memoria).
        /// DELETE api/Mcp/session/{sessionId}
        /// </summary>
        [HttpDelete("session/{sessionId}")]
        public ActionResult EndSession(string sessionId)
        {
            if (_sessions.TryRemove(sessionId, out var service))
            {
                service.ClearHistory();
                return Ok(new { Message = "Sesion terminada." });
            }
            return NotFound(new { Message = "Sesion no encontrada." });
        }

        /// <summary>
        /// Endpoint para obtener información sobre las capacidades del asistente.
        /// GET api/Mcp/capabilities
        /// </summary>
        [HttpGet("capabilities")]
        [AllowAnonymous]
        public ActionResult<object> GetCapabilities()
        {
            return Ok(new
            {
                Name = "otAIku",
                Description = "Asistente experto en anime - MCP + LM Studio",
                Model = "llama-3.2-3b-instruct",
                Features = new[]
                {
                    "Memoria de conversacion",
                    "Busqueda por titulo, genero, año, estudio, tipo",
                    "Top animes mejor puntuados",
                    "Detalles completos de cualquier anime",
                    "Recomendaciones personalizadas",
                    "Estadisticas del catalogo"
                },
                Tools = new[]
                {
                    new { Name = "BuscarAnimePorTitulo", Description = "Busca animes por titulo" },
                    new { Name = "BuscarAnimePorGenero", Description = "Busca por genero" },
                    new { Name = "BuscarAnimePorAnio", Description = "Busca por año" },
                    new { Name = "ObtenerTopAnimes", Description = "Mejores animes" },
                    new { Name = "ObtenerDetalleAnime", Description = "Info detallada por ID" },
                    new { Name = "BuscarAnimePorEstudio", Description = "Busca por estudio" },
                    new { Name = "ObtenerEstadisticas", Description = "Estadisticas del catalogo" },
                    new { Name = "RecomendarAnimesSimilares", Description = "Recomienda similares" },
                    new { Name = "BuscarAnimePorEstado", Description = "Busca por estado" },
                    new { Name = "BuscarAnimePorTipo", Description = "Busca por tipo" }
                }
            });
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public string? SessionId { get; set; }
    }

    public class ChatResponse
    {
        public bool Success { get; set; }
        public string Reply { get; set; } = string.Empty;
        public string? SessionId { get; set; }
    }

    public class SessionResponse
    {
        public string SessionId { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
