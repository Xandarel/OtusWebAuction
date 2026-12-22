namespace OtusWebAuction.Contracts.Events
{
    public record UserRegisteredEvent(Guid UserId, DateTime CreatedAt);
}
