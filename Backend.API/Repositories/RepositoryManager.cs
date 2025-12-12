using Microsoft.Extensions.Configuration;
using Shared.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Backend.API.Repositories
{
    /// <summary>
    /// Servicio singleton que gestiona qué repositorio está activo.
    /// Permite cambiar entre MySQL y Memoria en tiempo de ejecución.
    /// </summary>
    public class RepositoryManager
    {
        private IRepository<Anime> _activeRepository;
        private readonly IConfiguration _configuration;
        private bool _useMySQL;
        private readonly object _lock = new();

        // Posibles rutas del CSV
        private static readonly string[] CSV_PATHS = new[]
        {
            "Data/mal_anime.csv",
            "mal_anime.csv",
            "Data/anime.csv",
            "anime.csv"
        };

        public RepositoryManager(IConfiguration configuration)
        {
            _configuration = configuration;
            _useMySQL = configuration.GetValue<bool>("UseMySQL", false); // Por defecto Memoria
            
            // Inicializar con el repositorio configurado
            InitializeRepositoryAsync().Wait();
        }

        private async Task InitializeRepositoryAsync()
        {
            if (_useMySQL)
            {
                _activeRepository = new AnimeSqlRepository(_configuration);
                Console.WriteLine("[REPO MANAGER] Inicializado con MySQL");
            }
            else
            {
                var memRepo = new AnimeMemoryRepository();
                var csvPath = FindCsvFile();
                
                if (csvPath != null)
                {
                    Console.WriteLine($"[REPO MANAGER] Cargando CSV desde: {csvPath}");
                    await memRepo.LoadDataAsync(csvPath);
                    var count = (await memRepo.GetAllAsync()).Count;
                    Console.WriteLine($"[REPO MANAGER] Cargados {count} animes en memoria");
                }
                else
                {
                    Console.WriteLine("[REPO MANAGER] ADVERTENCIA: No se encontró archivo CSV");
                }
                
                _activeRepository = memRepo;
                Console.WriteLine("[REPO MANAGER] Inicializado con Memoria");
            }
        }

        /// <summary>
        /// Busca el archivo CSV en varias ubicaciones posibles.
        /// </summary>
        private string? FindCsvFile()
        {
            var baseDir = Directory.GetCurrentDirectory();
            Console.WriteLine($"[REPO MANAGER] Directorio base: {baseDir}");
            
            foreach (var relativePath in CSV_PATHS)
            {
                var fullPath = Path.Combine(baseDir, relativePath);
                if (File.Exists(fullPath))
                {
                    return fullPath;
                }
            }
            
            // Buscar recursivamente
            var dataDir = Path.Combine(baseDir, "Data");
            if (Directory.Exists(dataDir))
            {
                var csvFiles = Directory.GetFiles(dataDir, "*.csv");
                if (csvFiles.Length > 0)
                {
                    return csvFiles[0];
                }
            }
            
            return null;
        }

        /// <summary>
        /// Obtiene el repositorio activo actual.
        /// </summary>
        public IRepository<Anime> GetActiveRepository()
        {
            lock (_lock)
            {
                return _activeRepository;
            }
        }

        /// <summary>
        /// Cambia el tipo de repositorio activo.
        /// </summary>
        public async Task<bool> SwitchRepositoryAsync(bool useMySQL)
        {
            lock (_lock)
            {
                if (_useMySQL == useMySQL)
                    return true; // Ya está en el modo solicitado
                
                _useMySQL = useMySQL;
            }

            try
            {
                if (useMySQL)
                {
                    lock (_lock)
                    {
                        _activeRepository = new AnimeSqlRepository(_configuration);
                    }
                    Console.WriteLine("[REPO MANAGER] Cambiado a MySQL");
                }
                else
                {
                    var memRepo = new AnimeMemoryRepository();
                    var csvPath = FindCsvFile();
                    
                    if (csvPath != null)
                    {
                        Console.WriteLine($"[REPO MANAGER] Cargando CSV desde: {csvPath}");
                        await memRepo.LoadDataAsync(csvPath);
                        var count = (await memRepo.GetAllAsync()).Count;
                        Console.WriteLine($"[REPO MANAGER] Cargados {count} animes en memoria");
                    }
                    else
                    {
                        Console.WriteLine("[REPO MANAGER] ADVERTENCIA: No se encontró archivo CSV");
                    }
                    
                    lock (_lock)
                    {
                        _activeRepository = memRepo;
                    }
                    Console.WriteLine("[REPO MANAGER] Cambiado a Memoria");
                }
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[REPO MANAGER ERROR] {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Migra los datos del repositorio de memoria al de MySQL.
        /// </summary>
        public async Task<(bool success, int count)> MigrateMemoryToMySQLAsync()
        {
            try
            {
                IRepository<Anime> memoryRepo;
                lock (_lock)
                {
                    if (_useMySQL)
                    {
                        return (false, 0);
                    }
                    memoryRepo = _activeRepository;
                }

                var animes = await memoryRepo.GetAllAsync();
                if (animes == null || animes.Count == 0)
                {
                    return (false, 0);
                }

                var sqlRepo = new AnimeSqlRepository(_configuration);
                
                int migrated = 0;
                foreach (var anime in animes)
                {
                    var existing = await sqlRepo.GetByIdAsync(anime.MyAnimeListId);
                    if (existing == null)
                    {
                        await sqlRepo.AddAsync(anime);
                        migrated++;
                    }
                }

                Console.WriteLine($"[REPO MANAGER] Migrados {migrated} animes a MySQL");
                return (true, migrated);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[REPO MANAGER ERROR] Migración fallida: {ex.Message}");
                return (false, 0);
            }
        }

        /// <summary>
        /// Indica si está usando MySQL.
        /// </summary>
        public bool IsUsingMySQL => _useMySQL;

        /// <summary>
        /// Obtiene el tipo de almacenamiento actual.
        /// </summary>
        public string GetStorageType() => _useMySQL ? "MySQL" : "Memoria";

        /// <summary>
        /// Importa los datos del CSV directamente a MySQL.
        /// </summary>
        public async Task<(bool success, int count)> ImportCsvToMySQLAsync()
        {
            try
            {
                var csvPath = FindCsvFile();
                if (csvPath == null)
                {
                    Console.WriteLine("[REPO MANAGER] ERROR: No se encontró el archivo CSV");
                    return (false, 0);
                }

                Console.WriteLine($"[REPO MANAGER] Importando CSV a MySQL desde: {csvPath}");

                // Cargar datos en memoria primero
                var tempMemRepo = new AnimeMemoryRepository();
                await tempMemRepo.LoadDataAsync(csvPath);
                var animes = await tempMemRepo.GetAllAsync();

                if (animes == null || animes.Count == 0)
                {
                    Console.WriteLine("[REPO MANAGER] ERROR: No hay datos en el CSV");
                    return (false, 0);
                }

                // Insertar en MySQL
                var sqlRepo = new AnimeSqlRepository(_configuration);
                int imported = 0;

                foreach (var anime in animes)
                {
                    try
                    {
                        var existing = await sqlRepo.GetByIdAsync(anime.MyAnimeListId);
                        if (existing == null)
                        {
                            await sqlRepo.AddAsync(anime);
                            imported++;
                        }
                    }
                    catch { /* Ignorar duplicados */ }
                }

                Console.WriteLine($"[REPO MANAGER] Importados {imported} animes a MySQL");
                return (true, imported);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[REPO MANAGER ERROR] Importación a MySQL fallida: {ex.Message}");
                return (false, 0);
            }
        }

        /// <summary>
        /// Recarga los datos del CSV en memoria.
        /// </summary>
        public async Task<(bool success, int count)> ReloadMemoryFromCsvAsync()
        {
            try
            {
                var csvPath = FindCsvFile();
                if (csvPath == null)
                {
                    Console.WriteLine("[REPO MANAGER] ERROR: No se encontró el archivo CSV");
                    return (false, 0);
                }

                Console.WriteLine($"[REPO MANAGER] Recargando memoria desde CSV: {csvPath}");

                var memRepo = new AnimeMemoryRepository();
                await memRepo.LoadDataAsync(csvPath);
                var count = (await memRepo.GetAllAsync()).Count;

                // Si estamos en modo memoria, actualizar el repo activo
                if (!_useMySQL)
                {
                    lock (_lock)
                    {
                        _activeRepository = memRepo;
                    }
                }

                Console.WriteLine($"[REPO MANAGER] Cargados {count} animes en memoria");
                return (true, count);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[REPO MANAGER ERROR] Recarga de memoria fallida: {ex.Message}");
                return (false, 0);
            }
        }
    }
}
