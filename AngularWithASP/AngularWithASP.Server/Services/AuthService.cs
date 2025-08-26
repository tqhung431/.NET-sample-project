using AngularWithASP.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AngularWithASP.Server.Models
{
    public interface IAuthService
    {
        Task<User> RegisterAsync(string username, string password, string role = "Customer");
        Task<string?> AuthenticatAsync(string username, string password);
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly PasswordHasher<User> _Hasher = new();
        
        public async Task<User> RegisterAsync(string username, string password, string role = "Customer")
        {
            if (await _db.Users.AnyAsync(u => u.Username == username))
                throw new Exception("Username already exists");
            var user = new User
            {
                Username = username,
                Role = role
            };
            user.PasswordHash = _Hasher.HashPassword(user, password);
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return user;
        }
        public async Task<string?> AuthenticatAsync(string username, string password)
        {
            var user = await _db.Users.SingleOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return null;
            var result = _Hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result != PasswordVerificationResult.Success)
                return null;

            // Create JWT
            var jwt = _config.GetSection("Jwt");
            var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt["Key"]));
            var creds = new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new System.Security.Claims.Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new System.Security.Claims.Claim(ClaimTypes.Name, user.Username),
                new System.Security.Claims.Claim(ClaimTypes.Role, user.Role)
            };

            var expires = DateTime.UtcNow.AddMinutes(double.Parse(jwt["ExpireMinutes"]));
            var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: creds
            );
            return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
        }
    }
   
}

