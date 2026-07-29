using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using EcomBackend.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace EcomBackend.Services
{
    /// <summary>
    /// ENCAPSULATION: the Cloudinary client + credentials are private and never
    /// exposed outside this class — everything else in the app only sees ICloudinaryService.
    /// </summary>
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryService(IConfiguration configuration)
        {
            // >>> INSERT YOUR CLOUDINARY CREDENTIALS IN appsettings.json under "Cloudinary" <<<
            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];

            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
        }

        public async Task<string> UploadImageAsync(IFormFile file, string folder)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("No file provided for upload.");

            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = folder,
                Transformation = new Transformation().Quality("auto").FetchFormat("auto")
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new Exception($"Cloudinary upload failed: {result.Error.Message}");

            return result.SecureUrl.ToString();
        }

        public async Task<bool> DeleteImageAsync(string publicIdOrUrl)
        {
            if (string.IsNullOrWhiteSpace(publicIdOrUrl)) return false;

            // Accept either a raw publicId or a full Cloudinary URL and extract the publicId.
            var publicId = publicIdOrUrl;
            if (publicIdOrUrl.StartsWith("http"))
            {
                var uri = new Uri(publicIdOrUrl);
                var segments = uri.AbsolutePath.Split('/');
                var fileName = segments.Last();
                publicId = Path.GetFileNameWithoutExtension(fileName);
                var folderIndex = Array.IndexOf(segments, "upload") + 2; // skip version segment
                if (folderIndex > 1 && folderIndex < segments.Length - 1)
                    publicId = string.Join("/", segments.Skip(folderIndex).Take(segments.Length - folderIndex - 1)) + "/" + publicId;
            }

            var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId));
            return result.Result == "ok";
        }
    }
}
