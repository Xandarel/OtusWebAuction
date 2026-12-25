namespace OtusWebAuction.BL.Interfaces.S3
{
    public interface IObjectStorage
    {
        Task PutAsync();
        Task GetAsync();
        Task DeleteAsync();
    }
}
