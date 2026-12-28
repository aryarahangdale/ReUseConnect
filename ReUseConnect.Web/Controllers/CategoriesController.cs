using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await _categoryService.GetAllAsync();
        return View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CategoryFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _categoryService.CreateAsync(new CategoryUpsertDto
        {
            Name = model.Name,
            IsActive = model.IsActive
        });

        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.Name), result.ErrorMessage ?? "Could not create category.");
            return View(model);
        }

        TempData["Success"] = $"Category \"{result.Data!.Name}\" created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var existing = await _categoryService.GetByIdAsync(id);
        if (existing == null)
            return NotFound();

        return View(new CategoryFormViewModel
        {
            Id = existing.Id,
            Name = existing.Name,
            IsActive = existing.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _categoryService.UpdateAsync(id, new CategoryUpsertDto
        {
            Name = model.Name,
            IsActive = model.IsActive
        });

        if (result.NotFound)
            return NotFound();

        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.Name), result.ErrorMessage ?? "Could not update category.");
            return View(model);
        }

        TempData["Success"] = $"Category \"{result.Data!.Name}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _categoryService.GetByIdAsync(id);
        if (existing == null)
            return NotFound();

        return View(existing);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (result.NotFound)
            return NotFound();

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }
}