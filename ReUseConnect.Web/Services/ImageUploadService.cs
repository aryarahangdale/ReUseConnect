using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ReUseConnect.Web.Services
{
    public class ImageUploadService : IImageUploadService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
        private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        private readonly string _webRootPath;
        private readonly string _uploadsFolderFullPath;

        public ImageUploadService(IWebHostEnvironment env)
        {
            _webRootPath = !string.IsNullOrWhiteSpace(env.WebRootPath)
                ? env.WebRootPath
                : Path.Combine(env.ContentRootPath, "wwwroot");

            _uploadsFolderFullPath = Path.GetFullPath(
                Path.Combine(_webRootPath, "uploads", "products"));
        }

        public async Task<(bool Success, string? RelativePath, string? ErrorMessage)> SaveProductImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return (false, null, "Please select a valid image file.");

            if (file.Length > MaxFileSizeBytes)
                return (false, null, "Image size must be 5 MB or less.");

            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                return (false, null, "Only .jpg, .jpeg, .png, and .webp images are allowed.");

            if (!await HasValidMagicBytesAsync(file, extension))
                return (false, null, "The uploaded file is not a valid image (file signature mismatch).");

            Directory.CreateDirectory(_uploadsFolderFullPath);

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var targetFullPath = Path.GetFullPath(Path.Combine(_uploadsFolderFullPath, uniqueFileName));

            // Path traversal guard
            if (!IsInsideUploadsFolder(targetFullPath))
                return (false, null, "Invalid upload path.");

            await using (var targetStream = new FileStream(targetFullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(targetStream);
            }

            return (true, $"/uploads/products/{uniqueFileName}", null);
        }

        public void DeleteProductImage(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            try
            {
                var trimmed = relativePath.TrimStart('/', '\\')
                    .Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar);

                var candidateFullPath = Path.GetFullPath(Path.Combine(_webRootPath, trimmed));

                if (!IsInsideUploadsFolder(candidateFullPath))
                    return;

                if (File.Exists(candidateFullPath))
                    File.Delete(candidateFullPath);
            }
            catch (IOException)
            {
                // Ignore transient file-lock issues so Edit does not crash
            }
            catch (UnauthorizedAccessException)
            {
                // Ignore permission errors on cleanup
            }
        }

        private bool IsInsideUploadsFolder(string fullPath)
        {
            var baseWithSeparator = _uploadsFolderFullPath.TrimEnd(Path.DirectorySeparatorChar)
                                    + Path.DirectorySeparatorChar;
            return fullPath.StartsWith(baseWithSeparator, StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<bool> HasValidMagicBytesAsync(IFormFile file, string extension)
        {
            var header = await ReadHeaderBytesAsync(file, 12);

            return extension switch
            {
                ".jpg" or ".jpeg" => header.Length >= 3 && header[..3].SequenceEqual(JpegSignature),
                ".png" => header.Length >= 8 && header[..8].SequenceEqual(PngSignature),
                ".webp" => header.Length >= 12
                           && header[..4].SequenceEqual("RIFF"u8)
                           && header[8..12].SequenceEqual("WEBP"u8),
                _ => false
            };
        }

        private static async Task<byte[]> ReadHeaderBytesAsync(IFormFile file, int count)
        {
            var buffer = new byte[count];
            await using var stream = file.OpenReadStream();
            var totalRead = 0;

            while (totalRead < count)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(totalRead, count - totalRead));
                if (read == 0)
                    break;
                totalRead += read;
            }

            return totalRead < count ? buffer[..totalRead] : buffer;
        }
    }
}
