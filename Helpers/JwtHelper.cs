using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace KeervaBotonics.API.Helpers
{
    public class JwtHelper
    {
        private readonly string _secret;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly int _expirationInHours;

        public JwtHelper(IConfiguration configuration)
        {
            _secret = configuration["Jwt:Secret"] ?? throw new InvalidOperationException("JWT Secret is not configured");
            _issuer = configuration["Jwt:Issuer"] ?? "KeervaBotonics";
            _audience = configuration["Jwt:Audience"] ?? "KeervaBotonicsApp";
            _expirationInHours = int.TryParse(configuration["Jwt:ExpirationInHours"], out var hours) ? hours : 8;
        }

        public string GenerateToken(int adminUserId, string email, string role, bool rememberMe = false)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("sub", adminUserId.ToString()),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role),
                new Claim("jti", Guid.NewGuid().ToString())
            };

            var expirationTime = rememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddHours(_expirationInHours);

            var token = new JwtSecurityToken(
                issuer: _issuer,
                audience: _audience,
                claims: claims,
                expires: expirationTime,
                signingCredentials: credentials
            );

            var tokenHandler = new JwtSecurityTokenHandler();
            return tokenHandler.WriteToken(token);
        }
    }
}
