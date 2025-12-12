using CsvHelper;
using CsvHelper.Configuration;
using Shared.Models;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Backend.API.Repositories
{
    /// <summary>
    /// Repositorio en memoria usando LINQ.
    /// NO afecta a la base de datos MySQL.
    /// Los cambios son locales y se pierden al reiniciar.
    /// </summary>
    public class AnimeMemoryRepository : IRepository<Anime>
    {
        private List<Anime> animes = new List<Anime>();

        public async Task LoadDataAsync(string filePath)
        {
            Console.WriteLine($"[MEMORIA] Cargando desde CSV: {filePath}");

            if (!File.Exists(filePath))
            {
                Console.WriteLine("[MEMORIA] Archivo CSV no encontrado.");
                return;
            }

            try
            {
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    Mode = CsvMode.RFC4180,
                    MissingFieldFound = null,
                    HeaderValidated = null,
                    PrepareHeaderForMatch = args => args.Header.ToLower(),
                    BadDataFound = null,
                };

                using (var reader = new StreamReader(filePath))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<AnimeMap>();
                    var records = csv.GetRecords<Anime>();
                    animes = records.ToList();
                    Console.WriteLine($"[MEMORIA] Cargados {animes.Count} animes en memoria.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MEMORIA ERROR] {ex.Message}");
            }

            await Task.CompletedTask;
        }

        public async Task<List<Anime>> GetAllAsync()
        {
            return animes;
        }

        public async Task<Anime> GetByIdAsync(int id)
        {
            return animes.FirstOrDefault(a => a.MyAnimeListId == id);
        }

        public async Task AddAsync(Anime entity)
        {
            // Generar un ID si no tiene
            if (entity.MyAnimeListId == 0)
            {
                entity.MyAnimeListId = animes.Count > 0 ? animes.Max(a => a.MyAnimeListId) + 1 : 1;
            }
            animes.Add(entity);
            Console.WriteLine($"[MEMORIA] Añadido: {entity.Title} (solo en memoria, no afecta BBDD)");
            await Task.CompletedTask;
        }

        public async Task UpdateAsync(Anime entity)
        {
            var index = animes.FindIndex(a => a.MyAnimeListId == entity.MyAnimeListId);
            if (index >= 0)
            {
                animes[index] = entity;
                Console.WriteLine($"[MEMORIA] Actualizado: {entity.Title} (solo en memoria, no afecta BBDD)");
            }
            await Task.CompletedTask;
        }

        public async Task DeleteAsync(int id)
        {
            var anime = animes.FirstOrDefault(a => a.MyAnimeListId == id);
            if (anime != null)
            {
                animes.Remove(anime);
                Console.WriteLine($"[MEMORIA] Eliminado ID:{id} (solo en memoria, no afecta BBDD)");
            }
            await Task.CompletedTask;
        }

        public string GetStorageType() => "Memoria";
        
        /// <summary>
        /// Obtiene todos los animes para posible migración a MySQL.
        /// </summary>
        public List<Anime> GetAllForMigration() => animes.ToList();
    }
}