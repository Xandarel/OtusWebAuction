namespace OtusWebAuction.Auth.BL.Interfaces
{
    public interface IUserEventsPublisher
    {
        Task PublishUserRegisteredAsync(Guid userId, DateTime createdAt, CancellationToken ct);
    }
}
