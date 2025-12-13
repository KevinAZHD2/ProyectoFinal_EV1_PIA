using System.Net.Http.Json;
using System.Net.Http.Headers;
using Shared.Models;
using System.Globalization;

// --- 1. CONFIGURACIÓN ---
var baseURL = "https://localhost:7123";

using var client = new HttpClient();
client.BaseAddress = new Uri(baseURL);

// Variables de sesión
string tokenGuardado = "";
string rolGuardado = "";
string usuarioGuardado = "";

// --- 2. BUCLE PRINCIPAL ---
bool salir = false;
while (!salir)
{
    Console.Clear();
    Console.WriteLine("====================================");
    Console.WriteLine("    CONSOLA DE GESTIÓN ANIMES     ");
    Console.WriteLine("====================================");

    if (string.IsNullOrEmpty(tokenGuardado))
    {
        Console.WriteLine("Estado: NO LOGUEADO");
        Console.WriteLine("1. [LOGIN] Iniciar Sesión");
        Console.WriteLine("2. [REGISTER] Registrar nuevo usuario");
        Console.WriteLine("3. [EXIT] Salir");
    }
    else
    {
        string tipoUsuario = rolGuardado == "Admin" ? "Administrador" : "Usuario";
        Console.WriteLine($"Estado: LOGUEADO como {usuarioGuardado} ({tipoUsuario})");

        // Mostrar modo de persistencia actual
        var modoActual = await ObtenerModoPersistencia();
        Console.WriteLine($"Persistencia: {modoActual}");

        Console.WriteLine("------------------------------------");
        Console.WriteLine("1. [GET] Ver lista de Animes");
        Console.WriteLine("2. [POST] Crear nuevo Anime");
        Console.WriteLine("3. [PUT] Actualizar un Anime");
        Console.WriteLine("4. [DELETE] Borrar un Anime");
        Console.WriteLine("5. [STORAGE] Cambiar Persistencia (MySQL/Memoria)");
        Console.WriteLine("6. [IMPORT] Importar CSV a MySQL/Memoria");
        Console.WriteLine("7. [LOG OUT] Cerrar Sesión");
        Console.WriteLine("8. [EXIT] Salir");
    }

    Console.Write("\n> Elige una opción: ");
    var opcion = Console.ReadLine();

    try
    {
        switch (opcion)
        {
            case "1":
                if (string.IsNullOrEmpty(tokenGuardado)) await Login();
                else await VerAnimes();
                break;

            case "2":
                if (string.IsNullOrEmpty(tokenGuardado)) await Registrarse();
                else
                {
                    if (rolGuardado == "Admin") await CrearAnime();
                    else MostrarErrorPermisos();
                }
                break;

            case "3":
                if (string.IsNullOrEmpty(tokenGuardado))
                {
                    salir = true;
                }
                else
                {
                    if (rolGuardado == "Admin") await ActualizarAnime();
                    else MostrarErrorPermisos();
                }
                break;

            case "4":
                if (!string.IsNullOrEmpty(tokenGuardado))
                {
                    if (rolGuardado == "Admin") await BorrarAnime();
                    else MostrarErrorPermisos();
                }
                else
                {
                    Console.WriteLine("\nOpción no válida.");
                }
                break;

            case "5":
                if (!string.IsNullOrEmpty(tokenGuardado))
                {
                    await CambiarPersistencia();
                }
                else
                {
                    Console.WriteLine("\nOpción no válida.");
                }
                break;

            case "6":
                if (!string.IsNullOrEmpty(tokenGuardado))
                {
                    await ImportarDatos();
                }
                else
                {
                    Console.WriteLine("\nOpción no válida.");
                }
                break;

            case "7":
                if (!string.IsNullOrEmpty(tokenGuardado))
                {
                    tokenGuardado = ""; rolGuardado = ""; usuarioGuardado = "";
                    client.DefaultRequestHeaders.Authorization = null;
                    Console.WriteLine("\nSesión cerrada.");
                }
                else
                {
                    Console.WriteLine("\nOpción no válida.");
                }
                break;

            case "8":
                if (!string.IsNullOrEmpty(tokenGuardado))
                {
                    salir = true;
                }
                else
                {
                    Console.WriteLine("\nOpción no válida.");
                }
                break;

            default:
                Console.WriteLine("\nOpción no válida.");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nERROR DE CONEXIÓN: {ex.Message}");
        Console.WriteLine("Asegúrate de que la API (Backend) está encendida.");
    }

    if (!salir)
    {
        Console.WriteLine("\nPulsa ENTER para continuar...");
        Console.ReadLine();
    }
}

void MostrarErrorPermisos()
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\nACCESO DENEGADO: No tienes permisos de Administrador.");
    Console.ResetColor();
}

// --- 3. FUNCIONES LÓGICAS ---

async Task Login()
{
    Console.WriteLine("\n--- INICIAR SESIÓN ---");
    Console.Write("Usuario: ");
    string user = Console.ReadLine();
    Console.Write("Contraseña: ");
    string pass = Console.ReadLine();

    var loginData = new UserLogin { Username = user, Password = pass };
    var response = await client.PostAsJsonAsync("/api/Auth/login", loginData);

    if (response.IsSuccessStatusCode)
    {
        var resultado = await response.Content.ReadFromJsonAsync<TokenResponse>();
        tokenGuardado = resultado.token;
        rolGuardado = resultado.role;
        usuarioGuardado = user;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenGuardado);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n¡Login Correcto! Bienvenido, {usuarioGuardado}.");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\nLogin Fallido. Usuario o contraseña incorrectos.");
        Console.ResetColor();
    }
}

async Task VerAnimes()
{
    Console.WriteLine("\n--- LISTA DE ANIMES ---");
    var response = await client.GetAsync("/api/Animes");

    if (response.IsSuccessStatusCode)
    {
        var lista = await response.Content.ReadFromJsonAsync<List<Anime>>();
        Console.WriteLine($"Hay un total de {lista.Count} animes disponibles.");
        Console.Write("¿Cuántos quieres ver? ");
        string cantidadStr = Console.ReadLine();

        if (int.TryParse(cantidadStr, out int cantidad) && cantidad > 0)
        {
            if (cantidad > lista.Count)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\nError: Has pedido {cantidad}, pero solo existen {lista.Count}.");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine($"\nMostrando los {cantidad} animes:");
                MostrarLista(lista.Take(cantidad));
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nError: Dato no válido (Introduce un número entero positivo).");
            Console.ResetColor();
        }
    }
    else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        Console.WriteLine("\nError 401: No tienes permiso.");
    else
        Console.WriteLine($"\nError al obtener datos: {response.StatusCode}");
}

void MostrarLista(IEnumerable<Anime> animes)
{
    foreach (var anime in animes)
    {
        Console.WriteLine($"[ID: {anime.MyAnimeListId}] - {anime.Title} (Año: {anime.ReleasedYear})");
    }
}

async Task CrearAnime()
{
    Console.WriteLine("\n--- CREAR NUEVO ANIME ---");
    Console.WriteLine("Introduce los datos del nuevo anime:");
    
    var anime = new Anime();
    
    // ID único basado en timestamp Unix
    int idUnico = (int)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;
    if (idUnico < 0) idUnico *= -1;
    anime.MyAnimeListId = idUnico;
    
    Console.WriteLine($"ID generado automáticamente: {idUnico}");
    
    anime.Title = LeerStringObligatorio("Título");
    anime.Description = LeerString("Descripción", "Sin descripción");
    anime.ImageUrl = LeerString("URL Imagen", "");
    anime.Type = LeerTipoAnime("Tipo", "TV");
    anime.Status = LeerString("Estado", "Finished Airing");
    anime.Premiered = LeerString("Estreno (ej: Winter 2020)", "");
    anime.Genres = LeerString("Géneros (separados por coma)", "Action");
    anime.Studios = LeerString("Estudios", "");
    anime.Episodes = LeerEpisodios("Episodios", 12);
    anime.ReleasedYear = LeerAnio("Año", 2020);
    anime.Score = LeerScore("Puntuación", 7.0);
    
    var response = await client.PostAsJsonAsync("/api/Animes", anime);
    
    if (response.IsSuccessStatusCode)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\nAnime '{anime.Title}' creado correctamente con ID {anime.MyAnimeListId}.");
        Console.ResetColor();
    }
    else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
    {
        Console.WriteLine("\nError: Ya existe un anime con ese ID.");
    }
    else
    {
        Console.WriteLine($"\nError al crear: {response.StatusCode}");
    }
}

async Task ImportarDatos()
{
    Console.WriteLine("\n--- IMPORTAR DATOS DEL CSV ---");
    Console.WriteLine("1. Importar a MySQL");
    Console.WriteLine("2. Recargar en Memoria");
    Console.Write("\n> Elige opción: ");
    
    var opcion = Console.ReadLine();
    
    switch (opcion)
    {
        case "1":
            Console.WriteLine("\nImportando CSV a MySQL...");
            var responseMysql = await client.PostAsync("/api/Storage/import-to-mysql", null);
            if (responseMysql.IsSuccessStatusCode)
            {
                var result = await responseMysql.Content.ReadFromJsonAsync<ImportResult>();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nImportados {result?.ImportedCount ?? 0} animes a MySQL.");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\nError al importar a MySQL.");
                Console.ResetColor();
            }
            break;
            
        case "2":
            Console.WriteLine("\nRecargando CSV en Memoria...");
            var responseMem = await client.PostAsync("/api/Storage/import-to-memory", null);
            if (responseMem.IsSuccessStatusCode)
            {
                var result = await responseMem.Content.ReadFromJsonAsync<ImportResult>();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nCargados {result?.LoadedCount ?? 0} animes en memoria.");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\nError al cargar en memoria.");
                Console.ResetColor();
            }
            break;
            
        default:
            Console.WriteLine("\nOpción no válida.");
            break;
    }
}

string LeerStringObligatorio(string campo)
{
    while (true)
    {
        Console.Write($"{campo}: ");
        string input = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(input)) return input;
        Console.WriteLine("Este campo es obligatorio.");
    }
}

async Task BorrarAnime()
{
    Console.WriteLine("\n--- BORRAR ANIME ---");
    Console.Write("Introduce el ID del anime a borrar: ");
    string idStr = Console.ReadLine();

    if (int.TryParse(idStr, out int id))
    {
        var response = await client.DeleteAsync($"/api/Animes/{id}");
        if (response.IsSuccessStatusCode)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\nAnime {id} borrado correctamente.");
            Console.ResetColor();
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            Console.WriteLine("\nError 403: No tienes permisos.");
        else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            Console.WriteLine("\nError 404: Ese anime no existe.");
        else
            Console.WriteLine($"\nError al borrar: {response.StatusCode}");
    }
    else Console.WriteLine("ID inválido.");
}

async Task ActualizarAnime()
{
    Console.WriteLine("\n--- ACTUALIZAR ANIME ---");
    Console.Write("Introduce el ID del anime a editar: ");
    string idStr = Console.ReadLine();

    if (!int.TryParse(idStr, out int id))
    {
        Console.WriteLine("\nID inválido.");
        return;
    }

    var responseGet = await client.GetAsync($"/api/Animes/{id}");
    if (!responseGet.IsSuccessStatusCode)
    {
        Console.WriteLine("\nError 404: Ese anime no existe.");
        return;
    }

    var anime = await responseGet.Content.ReadFromJsonAsync<Anime>();

    Console.WriteLine($"\n--- Editando: {anime.Title} ---");
    Console.WriteLine("(Deja el campo vacío y pulsa ENTER para mantener el valor actual)");

    anime.Title = LeerString("Título", anime.Title);
    anime.Description = LeerString("Descripción", anime.Description);
    anime.ImageUrl = LeerString("URL Imagen", anime.ImageUrl);
    anime.Type = LeerString("Tipo (TV, Movie...)", anime.Type);
    anime.Status = LeerString("Estado", anime.Status);
    anime.Premiered = LeerString("Estreno", anime.Premiered);
    anime.Genres = LeerString("Géneros", anime.Genres);
    anime.Studios = LeerString("Estudios", anime.Studios);

    anime.Episodes = LeerDouble("Episodios", anime.Episodes);
    anime.ReleasedYear = LeerDouble("Año", anime.ReleasedYear);
    anime.Score = LeerDouble("Puntuación", anime.Score);
    anime.Popularity = LeerInt("Popularidad", anime.Popularity);

    var responsePut = await client.PutAsJsonAsync($"/api/Animes/{id}", anime);

    if (responsePut.IsSuccessStatusCode)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\nAnime actualizado correctamente.");
        Console.ResetColor();
    }
    else
    {
        Console.WriteLine($"\nError al actualizar: {responsePut.StatusCode}");
    }
}

// --- FUNCIONES DE PERSISTENCIA ---

async Task<string> ObtenerModoPersistencia()
{
    try
    {
        var response = await client.GetAsync("/api/Storage/type");
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<StorageResponse>();
            return result?.Type ?? "Desconocido";
        }
    }
    catch { }
    return "Desconocido";
}

async Task CambiarPersistencia()
{
    Console.WriteLine("\n--- CAMBIAR PERSISTENCIA ---");
    var modoActual = await ObtenerModoPersistencia();
    Console.WriteLine($"Modo actual: {modoActual}");
    Console.WriteLine();
    Console.WriteLine("1. MySQL (Base de datos)");
    Console.WriteLine("2. Memoria (LINQ / CSV)");
    Console.Write("\n> Elige el modo: ");
    
    var opcion = Console.ReadLine();
    bool useMySQL;
    
    switch (opcion)
    {
        case "1":
            useMySQL = true;
            break;
        case "2":
            useMySQL = false;
            break;
        default:
            Console.WriteLine("\nOpción no válida.");
            return;
    }
    
    var request = new { UseMySQL = useMySQL };
    var response = await client.PostAsJsonAsync("/api/Storage/switch", request);
    
    if (response.IsSuccessStatusCode)
    {
        var nuevoModo = await ObtenerModoPersistencia();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\nPersistencia cambiada a: {nuevoModo}");
        Console.ResetColor();
        
        if (!useMySQL)
        {
            Console.WriteLine("(Los cambios en este modo NO afectan la base de datos MySQL)");
        }
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\nError al cambiar la persistencia.");
        Console.ResetColor();
    }
}

// --- FUNCIONES AUXILIARES ---

string LeerString(string campo, string valorActual)
{
    Console.Write($"{campo} [{valorActual}]: ");
    string input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input)) return valorActual;
    return input;
}

double? LeerDouble(string nombreCampo, double? valorActual)
{
    while (true)
    {
        Console.Write($"{nombreCampo} [{valorActual}]: ");
        string input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input)) return valorActual;

        input = input.Replace('.', ',');

        if (double.TryParse(input, out double valorNuevo))
        {
            if (valorNuevo < 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: No puede ser negativo.");
                Console.ResetColor();
            }
            else return valorNuevo;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: No es un número válido.");
            Console.ResetColor();
        }
    }
}

int? LeerInt(string nombreCampo, int? valorActual)
{
    while (true)
    {
        Console.Write($"{nombreCampo} [{valorActual}]: ");
        string input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input)) return valorActual;

        if (int.TryParse(input, out int valorNuevo))
        {
            if (valorNuevo < 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: No puede ser negativo.");
                Console.ResetColor();
            }
            else return valorNuevo;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: Debes introducir un número entero.");
            Console.ResetColor();
        }
    }
}

string LeerTipoAnime(string campo, string valorActual)
{
    var tiposValidos = new[] { "TV", "Movie", "OVA", "ONA", "Special", "Music" };
    
    while (true)
    {
        Console.Write($"{campo} [{valorActual}] (TV, Movie, OVA, ONA, Special, Music): ");
        string input = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(input)) return valorActual;
        
        // Buscar coincidencia ignorando mayúsculas/minúsculas
        foreach (var tipo in tiposValidos)
        {
            if (tipo.Equals(input.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return tipo; // Devuelve el tipo con formato correcto
            }
        }
        
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: Tipo no válido. Valores aceptados: TV, Movie, OVA, ONA, Special, Music.");
        Console.ResetColor();
    }
}

double? LeerAnio(string campo, double? valorActual)
{
    int anioActual = DateTime.Now.Year;
    int anioMinimo = 1900;
    int anioMaximo = anioActual + 5;
    
    while (true)
    {
        Console.Write($"{campo} [{valorActual}] ({anioMinimo}-{anioMaximo}): ");
        string input = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(input)) return valorActual;
        
        input = input.Replace('.', ',');
        
        if (double.TryParse(input, out double anio))
        {
            if (anio < anioMinimo || anio > anioMaximo)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: El año debe estar entre {anioMinimo} y {anioMaximo}.");
                Console.ResetColor();
            }
            else return anio;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Debes introducir un año válido.");
            Console.ResetColor();
        }
    }
}

double? LeerScore(string campo, double? valorActual)
{
    while (true)
    {
        Console.Write($"{campo} [{valorActual}] (0-10): ");
        string input = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(input)) return valorActual;
        
        input = input.Replace('.', ',');
        
        if (double.TryParse(input, out double score))
        {
            if (score < 0 || score > 10)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: La puntuación debe estar entre 0 y 10.");
                Console.ResetColor();
            }
            else return score;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Debes introducir un número válido.");
            Console.ResetColor();
        }
    }
}

double? LeerEpisodios(string campo, double? valorActual)
{
    while (true)
    {
        Console.Write($"{campo} [{valorActual}]: ");
        string input = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(input)) return valorActual;
        
        if (int.TryParse(input, out int episodios))
        {
            if (episodios < 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: Los episodios no pueden ser negativos.");
                Console.ResetColor();
            }
            else return episodios;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Debes introducir un número entero.");
            Console.ResetColor();
        }
    }
}

async Task Registrarse()
{
    Console.WriteLine("\n--- REGISTRO DE USUARIO ---");
    Console.Write("Nuevo Usuario: ");
    string user = Console.ReadLine();
    Console.Write("Nueva Contraseña: ");
    string pass = Console.ReadLine();

    var registroData = new UserLogin { Username = user, Password = pass };
    var response = await client.PostAsJsonAsync("/api/Auth/register", registroData);

    if (response.IsSuccessStatusCode)
        Console.WriteLine("\nUsuario creado con éxito. Ahora puedes loguearte.");
    else
    {
        string error = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"\nError al registrar: {error}");
    }
}

// --- CLASES AUXILIARES ---

class TokenResponse
{
    public string token { get; set; }
    public string role { get; set; }
}

class StorageResponse
{
    public string Type { get; set; }
}

class ImportResult
{
    public int ImportedCount { get; set; }
    public int LoadedCount { get; set; }
}