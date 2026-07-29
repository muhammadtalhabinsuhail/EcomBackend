using Microsoft.AspNetCore.Http;

namespace EcomBackend.Interfaces
{
    /// <summary>
    /// Abstraction over the image-hosting provider. The rest of the app only ever
    /// talks to this interface, never to CloudinaryDotNet directly — so the provider
    /// could be swapped (S3, Azure Blob, etc.) without touching any controller/service.
    /// </summary>
    public interface ICloudinaryService
    {
        Task<string> UploadImageAsync(IFormFile file, string folder);
        Task<bool> DeleteImageAsync(string publicIdOrUrl);
    }
}
