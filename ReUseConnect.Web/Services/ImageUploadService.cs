using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ReUseConnect.Web.Services;

public class ImageUploadService : IImageUploadService
{
    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string[]> AllowedMimeByExtension =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new[] { "image/jpeg", "image/pjpeg" },
            [".jpeg"] = new[] { "image/jpeg", "image/pjpeg" },
            [".png"] = new[] { "image/png" },
            [".webp"] = new[] { "image/webp" }
        };

    private readonly IWebHostEnvironment _env;

    public ImageUploadService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<(bool Success, string? RelativePath, string? ErrorMessage)> SaveProductImageAsync(
        IFormFile file,
        CancellationToken ct = default)
    {
        if (file == null || file.Length == 0)
            return (false, null, "Please upload a product image.");

        if (file.Length > MaxBytes)
            return (false, null, "Image size must be 5 MB or less.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedMimeByExtension.TryGetValue(ext, out var allowedMimes))
            return (false, null, "Only JPG, JPEG, PNG, and WEBP images are allowed.");

        if (string.IsNullOrWhiteSpace(file.ContentType) ||
            !allowedMimes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return (false, null, "Invalid image content type. Please upload a valid JPG, PNG, or WEBP file.");
        }

        if (!await HasValidMagicBytesAsync(file, ext, ct))
            return (false, null, "The uploaded file content does not match a valid JPG, PNG, or WEBP image.");

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return (true, $"/uploads/products/{fileName}", null);
    }

    public void DeleteProductImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        // Only delete uploaded product files (protects seed images and NGO docs)
        if (!relativePath.StartsWith("/uploads/products/", StringComparison.OrdinalIgnoreCase))
            return;

        var productsRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "products"));
        var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, trimmed));

        if (!fullPath.StartsWith(productsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static async Task<bool> HasValidMagicBytesAsync(
        IFormFile file,
        string ext,
        CancellationToken ct)
    {
        var header = new byte[12];
        await using var readStream = file.OpenReadStream();
        var bytesRead = await readStream.ReadAsync(header.AsMemory(0, header.Length), ct);

        return ext switch
        {
            ".jpg" or ".jpeg" =>
                bytesRead >= 3 &&
                header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,

            ".png" =>
                bytesRead >= 8 &&
                header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,

            ".webp" =>
                bytesRead >= 12 &&
                header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 && // RIFF
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50, // WEBP

            _ => false
        };
    }
}