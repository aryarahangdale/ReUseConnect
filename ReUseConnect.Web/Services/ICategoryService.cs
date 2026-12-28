using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Services;

public record CategoryOperationResult(bool Success, bool NotFound, bool Conflict, string? ErrorMessage, CategoryDto? Data);

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync();
    Task<CategoryDto?> GetByIdAsync(int id);
    Task<CategoryOperationResult> CreateAsync(CategoryUpsertDto dto);
    Task<CategoryOperationResult> UpdateAsync(int id, CategoryUpsertDto dto);
    Task<CategoryOperationResult> DeleteAsync(int id);
}