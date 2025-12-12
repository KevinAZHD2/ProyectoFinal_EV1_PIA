using System.Security.Cryptography;
using System.Text;

namespace Backend.API.Helpers
{
    public static class PasswordHelper
    {
        public static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                // Convertimos el texto a bytes
                var bytes = Encoding.UTF8.GetBytes(password);

                // Calculamos el Hash
                var hash = sha256.ComputeHash(bytes);

                // Convertimos los bytes del hash a texto legible (Hexadecimal)
                var resultado = new StringBuilder();
                foreach (var b in hash)
                {
                    resultado.Append(b.ToString("x2"));
                }

                return resultado.ToString();
            }
        }
    }
}