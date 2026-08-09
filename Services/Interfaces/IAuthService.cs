using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Models;

namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse> LoginAsync(LoginRequest request);
        Task<AdminUser?> GetAdminUserByEmailAsync(string email);
    }
}
