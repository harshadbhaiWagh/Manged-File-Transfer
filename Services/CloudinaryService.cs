using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;
using MangedFileTransferV1.Models;

namespace MangedFileTransferV1.Services
{
    public interface ICloudinaryService
    {
        Task<ImageUploadResult> UploadFileAsync(IFormFile file);
        Task<DeletionResult> DeleteFileAsync(string publicId);
    }

    /// <summary>
    /// Handles file operations with Cloudinary storage.
    /// </summary>
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryService(IOptions<CloudinarySettings> config)
        {
            var acc = new Account(
                config.Value.CloudName.Trim(),
                config.Value.ApiKey.Trim(),
                config.Value.ApiSecret.Trim()
            );

            _cloudinary = new Cloudinary(acc);
        }



        /// <summary>
        /// Uploads a file to Cloudinary and returns the result.
        /// </summary>
        public async Task<ImageUploadResult> UploadFileAsync(IFormFile file)
        {
            var uploadResult = new ImageUploadResult();

            if (file.Length > 0)
            {
                using var stream = file.OpenReadStream();
                
                // Check if file is an image based on content type
                var contentType = file.ContentType?.ToLower() ?? "";
                bool isImage = contentType.StartsWith("image/");
                
                if (isImage)
                {
                    // Use ImageUploadParams for image files
                    var uploadParams = new ImageUploadParams
                    {
                        File = new FileDescription(file.FileName, stream),
                        Folder = "ManagedFileTransfer"
                    };
                    uploadResult = await _cloudinary.UploadAsync(uploadParams);
                }
                else
                {
                    // Use RawUploadParams for non-image files (documents, PDFs, etc.)
                    var uploadParams = new RawUploadParams
                    {
                        File = new FileDescription(file.FileName, stream),
                        Folder = "ManagedFileTransfer"
                    };
                    var rawResult = await _cloudinary.UploadAsync(uploadParams);
                    // Map to ImageUploadResult for compatibility
                    uploadResult.PublicId = rawResult.PublicId;
                    uploadResult.SecureUrl = rawResult.SecureUrl;
                    uploadResult.Error = rawResult.Error;
                }
            }

            return uploadResult;
        }

        public async Task<DeletionResult> DeleteFileAsync(string publicId)
        {
            var deleteParams = new DeletionParams(publicId);
            return await _cloudinary.DestroyAsync(deleteParams);
        }
    }
}
