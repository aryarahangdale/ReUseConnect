using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _db;

    public CategoryService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync();

        var counts = await _db.Products
            .GroupBy(p => p.CategoryId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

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
        var category = await _db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
            return null;

        var count = await _db.Products.CountAsync(p => p.CategoryId == id);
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
        var normalized = cleanName.ToLower();

        if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == normalized))
        {
            return new CategoryOperationResult(
                Success: false,
                NotFound: false,
                Conflict: true,
                ErrorMessage: $"Category \"{cleanName}\" already exists.",
                Data: null);
        }

        var created = new Category
        {
            Name = cleanName,
            IsActive = dto.IsActive
        };

        _db.Categories.Add(created);
        await _db.SaveChangesAsync();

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
        var existing = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null)
            return new CategoryOperationResult(false, true, false, "Category not found.", null);

        var cleanName = dto.Name.Trim();
        var normalized = cleanName.ToLower();

        if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == normalized && c.Id != id))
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
        await _db.SaveChangesAsync();

        var count = await _db.Products.CountAsync(p => p.CategoryId == id);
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
        var existing = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null)
            return new CategoryOperationResult(false, true, false, "Category not found.", null);

        var count = await _db.Products.CountAsync(p => p.CategoryId == id);
        if (count > 0)
        {
            return new CategoryOperationResult(
                Success: false,
                NotFound: false,
                Conflict: true,
                ErrorMessage: $"Cannot delete \"{existing.Name}\" because {count} listing(s) still reference it. Mark it Inactive instead.",
                Data: null);
        }

        _db.Categories.Remove(existing);
        await _db.SaveChangesAsync();
        return new CategoryOperationResult(true, false, false, null, null);
    }
}