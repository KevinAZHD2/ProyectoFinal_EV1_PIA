using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Shared.Models;
using Backend.API.Repositories;
using Backend.API.Helpers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Backend.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration configuration;
        private readonly IUserRepository userRepository;

        public AuthController(IConfiguration configuration, IUserRepository userRepository)
        {
            this.configuration = configuration;
            this.userRepository = userRepository;
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login([FromBody] UserLogin userLogin)
        {
            var user = await this.userRepository.GetUserByUsernameAsync(userLogin.Username);

            if (user == null) return Unauthorized("Usuario o contraseña incorrectos.");

            string passwordHasheada = PasswordHelper.HashPassword(userLogin.Password);

            if (user.Password != passwordHasheada || !user.Username.Equals(userLogin.Username, StringComparison.Ordinal))
            {
                return Unauthorized("Usuario o contraseña incorrectos.");
            }

            var tokenString = GenerateToken(user);

            return Ok(new { token = tokenString, role = user.Role });
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register([FromBody] UserLogin userRegister)
        {
            if (string.IsNullOrEmpty(userRegister.Username) || string.IsNullOrEmpty(userRegister.Password))
            {
                return BadRequest("Faltan datos.");
            }

            var existingUser = await this.userRepository.GetUserByUsernameAsync(userRegister.Username);
            if (existingUser != null) return BadRequest("El usuario ya existe.");

            string passwordHasheada = PasswordHelper.HashPassword(userRegister.Password);

            var newUser = new User
            {
                Username = userRegister.Username,
                Password = passwordHasheada,
                Role = "User"
            };

            await this.userRepository.CreateUserAsync(newUser);

            return Ok(new { message = "Usuario registrado con éxito" });
        }

        private string GenerateToken(User user)
        {
            var jwtSettings = this.configuration.GetSection("Jwt");
            var keyBytes = Encoding.ASCII.GetBytes(jwtSettings["Key"]);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var creds = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}