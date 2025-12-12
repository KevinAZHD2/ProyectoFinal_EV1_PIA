using Backend.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Backend.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AnimesController : ControllerBase
    {
        private readonly RepositoryManager _repoManager;

        public AnimesController(RepositoryManager repoManager)
        {
            _repoManager = repoManager;
        }

        // Obtiene el repositorio activo actual
        private IRepository<Anime> Repository => _repoManager.GetActiveRepository();

        // 1. OBTENER TODOS (READ)
        [HttpGet]
        public async Task<ActionResult<object>> Get([FromQuery] int page = 0, [FromQuery] int limit = 0, [FromQuery] string search = null)
        {
            var todos = await Repository.GetAllAsync();
            var query = todos.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(a => a.Title != null &&
                                         a.Title.Contains(search, System.StringComparison.OrdinalIgnoreCase));
            }

            if (limit > 0)
            {
                if (page <= 0) page = 1;
                var totalAnimes = query.Count();
                var animesPaginados = query.Skip((page - 1) * limit).Take(limit).ToList();

                return Ok(new
                {
                    Total = totalAnimes,
                    Data = animesPaginados
                });
            }
            else
            {
                return Ok(query.ToList());
            }
        }

        // 2. OBTENER UNO (READ BY ID)
        [HttpGet("{id}")]
        public async Task<ActionResult<Anime>> GetById(int id)
        {
            var anime = await Repository.GetByIdAsync(id);

            if (anime == null)
            {
                return NotFound($"No existe el anime con ID {id}");
            }

            return Ok(anime);
        }

        // 3. CREAR NUEVO (CREATE - POST)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Post(Anime anime)
        {
            if (anime == null) return BadRequest("El anime no puede ser nulo");

            var existente = await Repository.GetByIdAsync(anime.MyAnimeListId);
            if (existente != null)
            {
                return BadRequest($"Ya existe un anime con el ID {anime.MyAnimeListId}");
            }

            await Repository.AddAsync(anime);
            return CreatedAtAction(nameof(GetById), new { id = anime.MyAnimeListId }, anime);
        }

        // 4. ACTUALIZAR (UPDATE - PUT)
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Put(int id, Anime anime)
        {
            if (id != anime.MyAnimeListId)
            {
                return BadRequest("El ID de la URL no coincide con el ID del anime enviado.");
            }

            var existente = await Repository.GetByIdAsync(id);
            if (existente == null)
            {
                return NotFound($"No se puede editar. No existe el anime con ID {id}");
            }

            await Repository.UpdateAsync(anime);

            return NoContent();
        }

        // 5. BORRAR (DELETE)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Delete(int id)
        {
            var existente = await Repository.GetByIdAsync(id);

            if (existente == null)
            {
                return NotFound($"No se puede borrar. No existe el anime con ID {id}");
            }

            await Repository.DeleteAsync(id);
            return NoContent();
        }
    }
}