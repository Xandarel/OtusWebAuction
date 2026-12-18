using OtusWebAuction.Auth.BL.Users.Dto;
using OtusWebAuction.Auth.BL.Users.Register;
using OtusWebAuction.Auth.BL.Users.Update;

namespace OtusWebAuction.Auth.BL.Interfaces
{
    public interface IUserRepository
    {
        Task<UserDto> CreateUser(RegisterUserRequest request, string passwordHash, CancellationToken ct);
        Task<LoginUserDto?> GetUserByEmail(string email, CancellationToken ct);
        Task<UserDto?> UpdateUser(Guid userId, UpdateUserRequest request, CancellationToken ct);
        Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct);
    }
}
