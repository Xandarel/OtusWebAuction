using OtusWebAuction.Contracts.Enums;

namespace OtusWebAuction.Auth.DB.Models
{
    public class Role
    {
        public long Id { get; set; }

        public required UserRole RoleName { get; set; }
    }
}
