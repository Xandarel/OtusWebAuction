namespace OtusWebAuction.BL.Interfaces.User
{
    public interface IUserRepository
    {
        /// <summary>
        /// Гарантирует наличие строки пользователя для FK (идемпотентно).
        /// </summary>
        Task EnsureExistsAsync(Guid id, CancellationToken ct);
    }
}
