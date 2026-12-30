using System.Collections.Concurrent;
using OtusWebAuction.BL.Interfaces.S3;

namespace OtusWebAuction.IntegrationTests.Infrastructure
{
    /// <summary>
    /// Хранилище объектов в памяти для интеграционных тестов.
    /// </summary>
    public sealed class InMemoryObjectStorage : IObjectStorage
    {
        private readonly ConcurrentDictionary<string, StoredBytes> _objects = new(StringComparer.Ordinal);

        public async Task PutAsync(string objectKey, Stream content, string contentType, CancellationToken ct)
        {
            using MemoryStream buffer = new();
            await content.CopyToAsync(buffer, ct);
            _objects[objectKey] = new StoredBytes(buffer.ToArray(), contentType);
        }

        public Task<StoredObject?> GetAsync(string objectKey, CancellationToken ct)
        {
            if (!_objects.TryGetValue(objectKey, out StoredBytes? stored))
            {
                return Task.FromResult<StoredObject?>(null);
            }

            MemoryStream stream = new(stored.Content, writable: false);
            return Task.FromResult<StoredObject?>(new StoredObject(stream, stored.ContentType, stream));
        }

        public Task DeleteAsync(string objectKey, CancellationToken ct)
        {
            _objects.TryRemove(objectKey, out _);
            return Task.CompletedTask;
        }

        private sealed record StoredBytes(byte[] Content, string ContentType);
    }
}
