using Microsoft.EntityFrameworkCore;
using OtusWebAuction.Auth.BL.Interfaces;
using OtusWebAuction.Auth.BL.Users.Dto;
using OtusWebAuction.Auth.BL.Users.Register;
using OtusWebAuction.Auth.BL.Users.Update;
using OtusWebAuction.Auth.DB.Context;
using OtusWebAuction.Auth.DB.Mapper;
using OtusWebAuction.Auth.DB.Models;

namespace OtusWebAuction.Auth.DB.Repositories
{
    public sealed class UserRepository(AuthDbContext dbContext) : IUserRepository
    {
        public async Task<UserDto> CreateUser(RegisterUserRequest request, string passwordHash, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            User user = UserMapper.ToUser(request);
            user.Password = passwordHash;
            user.CreatedDate = now;
            user.LastUpdatedDate = now;

            await dbContext.Users.AddAsync(user, ct);
            await dbContext.SaveChangesAsync(ct);

            return UserMapper.ToUserDto(user);
        }

        public async Task<UserDto?> UpdateUser(Guid userId, UpdateUserRequest request, CancellationToken ct)
        {
            User? user = await dbContext
                .Users
                .FirstOrDefaultAsync(x => x.Id == userId, ct);

            if (user is null)
            {
                return null;
            }

            UserMapper.Apply(request, user);
            user.LastUpdatedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(ct);

            return UserMapper.ToUserDto(user);
        }

        public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            var user = await dbContext.Users
                .Include(x=>x.Role)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (user is null)
            {
                return null;
            }

            return UserMapper.ToUserDto(user);
        }

        public async Task<LoginUserDto?> GetUserByEmail(string email, CancellationToken ct)
        {
            var user = await dbContext.Users
                .Include(u => u.Role)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == email, ct);

            if (user is null)
            {
                return null;
            }

            return UserMapper.ToLoginUserDto(user);
        }
    }
}
