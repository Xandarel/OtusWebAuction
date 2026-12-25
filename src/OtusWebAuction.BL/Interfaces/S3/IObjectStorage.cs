namespace OtusWebAuction.BL.Interfaces.S3
{
    public interface IObjectStorage
    {
        Task PutAsync(string objectKey, Stream content, string contentType, CancellationToken ct);

        Task<StoredObject?> GetAsync(string objectKey, CancellationToken ct);

        Task DeleteAsync(string objectKey, CancellationToken ct);
    }
}
