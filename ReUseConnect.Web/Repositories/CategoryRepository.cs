using Microsoft.EntityFrameworkCore;
using ReUseConnect.Web.Data;
using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly ApplicationDbContext _db;

    public CategoryRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Category>> GetAllAsync() =>
        _db.Categories
            .AsNoTracking().OrderBy(c => c.Id)
            .ToListAsync();

    public Task<Category?> GetByIdAsync(int id) =>
        _db.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var normalized = name.Trim().ToLower();
        return _db.Categories.AnyAsync(c =>
            c.Name.ToLower() == normalized &&
            (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public Task<int> CountProductsAsync(int categoryId) =>
        _db.Products.CountAsync(p => p.CategoryId == categoryId);

    public Task<Dictionary<int, int>> GetProductCountsAsync() =>
        _db.Products
            .GroupBy(p => p.CategoryId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<Category> AddAsync(Category category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(Category category)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Category category)
    {
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
    }
}