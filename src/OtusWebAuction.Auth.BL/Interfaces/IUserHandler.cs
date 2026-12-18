using OtusWebAuction.Auth.BL.Users.Dto;
using OtusWebAuction.Auth.BL.Users.Login;
using OtusWebAuction.Auth.BL.Users.Register;
using OtusWebAuction.Auth.BL.Users.Update;

namespace OtusWebAuction.Auth.BL.Interfaces
{
    public interface IUserHandler
    {
        Task<UserDto?> GetByIdAsync(Guid userId, CancellationToken ct);
        Task<AuthUserDto> LoginUser(LoginUserRequest request, CancellationToken ct);
        Task<AuthUserDto> RegisterUser(RegisterUserRequest request, CancellationToken ct);
        Task<AuthUserDto> UpdateUser(Guid userId, UpdateUserRequest request, CancellationToken ct);
    }
}
