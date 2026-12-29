using Microsoft.AspNetCore.Http;

namespace ReUseConnect.Web.Services;

public interface IImageUploadService
{
    Task<(bool Success, string? RelativePath, string? ErrorMessage)> SaveProductImageAsync(
        IFormFile file,
        CancellationToken ct = default);

    void DeleteProductImage(string? relativePath);
}