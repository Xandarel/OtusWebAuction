using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using OtusWebAuction.BL.Interfaces.S3;
using OtusWebAuction.Options;

namespace OtusWebAuction.Storage
{
    public sealed class S3ObjectStorage(IAmazonS3 s3, IOptions<S3Options> options) : IObjectStorage
    {
        public async Task PutAsync(string objectKey, Stream content, string contentType, CancellationToken ct)
        {
            PutObjectRequest request = new()
            {
                BucketName = options.Value.Bucket,
                Key = objectKey,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
                UseChunkEncoding = false
            };
            if (content.CanSeek)
            {
                request.Headers.ContentLength = content.Length - content.Position;
            }

            await s3.PutObjectAsync(request, ct);
        }

        public async Task<StoredObject?> GetAsync(string objectKey, CancellationToken ct)
        {
            try
            {
                GetObjectResponse response = await s3.GetObjectAsync(options.Value.Bucket, objectKey, ct);
                string contentType = string.IsNullOrWhiteSpace(response.Headers.ContentType)
                    ? "application/octet-stream"
                    : response.Headers.ContentType;

                return new StoredObject(response.ResponseStream, contentType, response);
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public Task DeleteAsync(string objectKey, CancellationToken ct) =>
            s3.DeleteObjectAsync(options.Value.Bucket, objectKey, ct);
    }
}
