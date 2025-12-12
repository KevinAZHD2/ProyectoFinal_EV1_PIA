using Backend.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Models;

namespace Backend.API.Controllers
{
    /// <summary>
    /// Controlador para gestionar el tipo de almacenamiento (MySQL o Memoria).
    /// Permite cambiar la persistencia e importar datos del CSV a MySQL.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class StorageController : ControllerBase
    {
        private readonly RepositoryManager _repoManager;

        public StorageController(RepositoryManager repoManager)
        {
            _repoManager = repoManager;
        }

        /// <summary>
        /// Obtiene el tipo de almacenamiento actual.
        /// GET api/Storage/type
        /// </summary>
        [HttpGet("type")]
        [AllowAnonymous]
        public ActionResult<object> GetStorageType()
        {
            return Ok(new { Type = _repoManager.GetStorageType() });
        }

        /// <summary>
        /// Cambia el tipo de almacenamiento.
        /// POST api/Storage/switch
        /// </summary>
        [HttpPost("switch")]
        public async Task<ActionResult> SwitchStorage([FromBody] SwitchStorageRequest request)
        {
            var success = await _repoManager.SwitchRepositoryAsync(request.UseMySQL);
            
            if (success)
            {
                return Ok(new 
                { 
                    Success = true, 
                    Type = _repoManager.GetStorageType()
                });
            }
            
            return StatusCode(500, new { Success = false, Message = "Error al cambiar el repositorio" });
        }

        /// <summary>
        /// Importa los datos del CSV a MySQL.
        /// POST api/Storage/import-to-mysql
        /// </summary>
        [HttpPost("import-to-mysql")]
        public async Task<ActionResult> ImportToMySQL()
        {
            var (success, count) = await _repoManager.ImportCsvToMySQLAsync();
            
            if (success)
            {
                return Ok(new 
                { 
                    Success = true, 
                    ImportedCount = count,
                    Message = $"Se importaron {count} animes a MySQL."
                });
            }
            
            return StatusCode(500, new { Success = false, Message = "Error al importar datos a MySQL" });
        }

        /// <summary>
        /// Importa los datos del CSV a Memoria.
        /// POST api/Storage/import-to-memory
        /// </summary>
        [HttpPost("import-to-memory")]
        public async Task<ActionResult> ImportToMemory()
        {
            var (success, count) = await _repoManager.ReloadMemoryFromCsvAsync();
            
            if (success)
            {
                return Ok(new 
                { 
                    Success = true, 
                    LoadedCount = count,
                    Message = $"Se cargaron {count} animes en memoria desde el CSV."
                });
            }
            
            return StatusCode(500, new { Success = false, Message = "Error al cargar datos en memoria" });
        }
    }

    public class SwitchStorageRequest
    {
        public bool UseMySQL { get; set; }
    }
}
