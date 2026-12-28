using ReUseConnect.Web.Models;

namespace ReUseConnect.Web.Repositories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
    Task<int> CountProductsAsync(int categoryId);
    Task<Dictionary<int, int>> GetProductCountsAsync();
    Task<Category> AddAsync(Category category);
    Task UpdateAsync(Category category);
    Task DeleteAsync(Category category);
}