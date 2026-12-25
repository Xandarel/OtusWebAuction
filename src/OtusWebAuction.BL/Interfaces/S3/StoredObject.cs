namespace OtusWebAuction.BL.Interfaces.S3
{
    /// <summary>
    /// Объект, прочитанный из хранилища. Поток нужно освободить после отдачи клиенту.
    /// </summary>
    public sealed class StoredObject : IDisposable
    {
        private readonly IDisposable _owner;

        public StoredObject(Stream content, string contentType, IDisposable owner)
        {
            Content = content;
            ContentType = contentType;
            _owner = owner;
        }

        public Stream Content { get; }

        public string ContentType { get; }

        public void Dispose() => _owner.Dispose();
    }
}
