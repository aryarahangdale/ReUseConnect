using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReUseConnect.Web.Models;
using ReUseConnect.Web.Services;

namespace ReUseConnect.Web.Controllers.Api;

[ApiController]
[Route("api/categories")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class CategoriesApiController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesApiController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _categoryService.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _categoryService.GetByIdAsync(id);
        return item == null ? NotFound(new { message = $"Category #{id} not found." }) : Ok(item);
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CategoryUpsertDto dto)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await _categoryService.CreateAsync(dto);
        if (!result.Success)
            return Conflict(new { message = result.ErrorMessage });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryUpsertDto dto)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await _categoryService.UpdateAsync(id, dto);
        if (result.NotFound)
            return NotFound(new { message = result.ErrorMessage });
        if (!result.Success)
            return Conflict(new { message = result.ErrorMessage });

        return Ok(result.Data);
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (result.NotFound)
            return NotFound(new { message = result.ErrorMessage });
        if (!result.Success)
            return Conflict(new { message = result.ErrorMessage });

        return NoContent();
    }
}