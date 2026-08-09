using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Services.Interfaces;
using KeervaBotonics.API.Helpers;

namespace KeervaBotonics.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly JwtHelper _jwtHelper;
        private readonly ILogger<AuthService> _logger;

        public AuthService(AppDbContext context, JwtHelper jwtHelper, ILogger<AuthService> logger)
        {
            _context = context;
            _jwtHelper = jwtHelper;
            _logger = logger;
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest request)
        {
            var user = await _context.AdminUsers.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
            
            if (user == null)
            {
                _logger.LogWarning($"Login attempt with non-existent email: {request.Email}");
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            // Check if account is locked
            if (user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow)
            {
                throw new InvalidOperationException($"Account locked until {user.LockedUntil:yyyy-MM-dd HH:mm:ss}");
            }

            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                user.FailedLoginAttempts++;
                
                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
                    _logger.LogWarning($"Account locked: {request.Email}");
                }

                _context.AdminUsers.Update(user);
                await _context.SaveChangesAsync();

                _logger.LogWarning($"Failed login attempt for: {request.Email}");
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            // Reset failed attempts
            user.FailedLoginAttempts = 0;
            user.LockedUntil = null;
            user.LastLoginAt = DateTime.UtcNow;
            _context.AdminUsers.Update(user);
            await _context.SaveChangesAsync();

            // Generate token
            var token = _jwtHelper.GenerateToken(user.AdminUserId, user.Email, user.Role, request.RememberMe);
            var expirationTime = request.RememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddHours(8);

            _logger.LogInformation($"User logged in: {user.Email}");

            return new LoginResponse
            {
                Token = token,
                ExpiresAt = expirationTime,
                AdminUser = new AdminUserResponse
                {
                    AdminUserId = user.AdminUserId,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }

        public async Task<AdminUser?> GetAdminUserByEmailAsync(string email)
        {
            return await _context.AdminUsers.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        }
    }
}
