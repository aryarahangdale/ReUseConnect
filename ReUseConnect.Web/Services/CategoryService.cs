using ReUseConnect.Web.Models;
using ReUseConnect.Web.Repositories;

namespace ReUseConnect.Web.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repo;

    public CategoryService(ICategoryRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        var categories = await _repo.GetAllAsync();
        var counts = await _repo.GetProductCountsAsync();

        return categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Name = c.Name,
            IsActive = c.IsActive,
            ProductCount = counts.TryGetValue(c.Id, out var count) ? count : 0
        }).ToList();
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var category = await _repo.GetByIdAsync(id);
        if (category == null)
            return null;

        var count = await _repo.CountProductsAsync(id);
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            IsActive = category.IsActive,
            ProductCount = count
        };
    }

    public async Task<CategoryOperationResult> CreateAsync(CategoryUpsertDto dto)
    {
        var cleanName = dto.Name.Trim();
        if (await _repo.ExistsByNameAsync(cleanName))
        {
            return new CategoryOperationResult(
                Success: false,
                NotFound: false,
                Conflict: true,
                ErrorMessage: $"Category \"{cleanName}\" already exists.",
                Data: null);
        }

        var created = await _repo.AddAsync(new Category
        {
            Name = cleanName,
            IsActive = dto.IsActive
        });

        return new CategoryOperationResult(
            Success: true,
            NotFound: false,
            Conflict: false,
            ErrorMessage: null,
            Data: new CategoryDto
            {
                Id = created.Id,
                Name = created.Name,
                IsActive = created.IsActive,
                ProductCount = 0
            });
    }

    public async Task<CategoryOperationResult> UpdateAsync(int id, CategoryUpsertDto dto)
    {
        var existing = await _repo.GetByIdAsync(id);
        if (existing == null)
            return new CategoryOperationResult(false, true, false, "Category not found.", null);

        var cleanName = dto.Name.Trim();
        if (await _repo.ExistsByNameAsync(cleanName, excludeId: id))
        {
            return new CategoryOperationResult(
                Success: false,
                NotFound: false,
                Conflict: true,
                ErrorMessage: $"Another category named \"{cleanName}\" already exists.",
                Data: null);
        }

        existing.Name = cleanName;
        existing.IsActive = dto.IsActive;
        await _repo.UpdateAsync(existing);

        var count = await _repo.CountProductsAsync(id);
        return new CategoryOperationResult(
            Success: true,
            NotFound: false,
            Conflict: false,
            ErrorMessage: null,
            Data: new CategoryDto
            {
                Id = existing.Id,
                Name = existing.Name,
                IsActive = existing.IsActive,
                ProductCount = count
            });
    }

    public async Task<CategoryOperationResult> DeleteAsync(int id)
    {
        var existing = await _repo.GetByIdAsync(id);
        if (existing == null)
            return new CategoryOperationResult(false, true, false, "Category not found.", null);

        var count = await _repo.CountProductsAsync(id);
        if (count > 0)
        {
            return new CategoryOperationResult(
                Success: false,
                NotFound: false,
                Conflict: true,
                ErrorMessage: $"Cannot delete \"{existing.Name}\" because {count} listing(s) still reference it. Mark it Inactive instead.",
                Data: null);
        }

        await _repo.DeleteAsync(existing);
        return new CategoryOperationResult(true, false, false, null, null);
    }
}