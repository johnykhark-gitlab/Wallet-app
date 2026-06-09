using Microsoft.AspNetCore.Mvc;
using Wallet.API.Data;
using Wallet.API.DTOs;
using Wallet.API.Models;
using Wallet.API.Services;

namespace Wallet.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly JwtService _jwt;

        public AuthController(AppDbContext context, JwtService jwt)
        {
            _context = context;
            _jwt = jwt;
        }

        // 🔐 REGISTER
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            try
            {
                if (dto == null)
                    return BadRequest("Invalid request");

                if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
                    return BadRequest("Email and Password are required");

                var exists = _context.Users.Any(x => x.Email == dto.Email);
                if (exists)
                    return BadRequest("Email already exists");

                var user = new User
                {
                    Name = dto.Name,
                    Email = dto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                    Role = string.IsNullOrEmpty(dto.Role) ? "User" : dto.Role // default role
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // create wallet
                var wallet = new Wallets
                {
                    UserId = user.Id,
                    Balance = 0
                };

                _context.Wallets.Add(wallet);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "User registered successfully"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Something went wrong",
                    error = ex.Message
                });
            }
        }

        // 🔐 LOGIN
        [HttpPost("login")]
        public IActionResult Login(LoginDto dto)
        {
            try
            {
                if (dto == null)
                    return BadRequest("Invalid request");

                var user = _context.Users.FirstOrDefault(x => x.Email == dto.Email);

                if (user == null)
                    return Unauthorized("Invalid email or password");

                var isValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

                if (!isValid)
                    return Unauthorized("Invalid email or password");

                var token = _jwt.GenerateToken(user);

                return Ok(new
                {
                    token,
                    user = new
                    {
                        user.Id,
                        user.Name,
                        user.Email,
                        user.Role
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Login failed",
                    error = ex.Message
                });
            }
        }
    }
}