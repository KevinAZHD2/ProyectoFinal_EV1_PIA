namespace Shared.Models
{
    //Clase User que representa un usuario
    public class User
    {
        public int Id { get; set; } //ID
        public string Username { get; set; } //Nombre
        public string Password { get; set; } //Contraseña
        public string Role { get; set; } //Rol
    }
    //Clase UserLogin que representa un usuario para login
    public class UserLogin
    {
        public string Username { get; set; } //Nombre
        public string Password { get; set; } //Contraseña
    }
}