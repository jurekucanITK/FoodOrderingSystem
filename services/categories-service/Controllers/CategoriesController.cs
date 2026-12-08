using FoodOrdering.CategoriesService.Data;
using FoodOrdering.CategoriesService.Dtos;
using FoodOrdering.CategoriesService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace FoodOrdering.CategoriesService.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController(CategoriesDbContext db) : ControllerBase
{
    private const int MaxBulkSize = 50;

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<List<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<List<CategoryDto>> GetAll()
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description))
            .ToListAsync();
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description))
            .FirstOrDefaultAsync();

        if (category is null)
        {
            return Problem(detail: $"Category {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return category;
    }

    [HttpPost]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryDto dto)
    {
        var name = dto.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name == name))
        {
            return Problem(detail: $"Category {name} already exists", statusCode: StatusCodes.Status409Conflict);
        }

        var category = new Category { Name = name, Description = dto.Description };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, ToDto(category));
    }

    [HttpPost("bulk")]
    [ProducesResponseType<List<CategoryDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<List<CategoryDto>>> CreateBulk(List<CreateCategoryDto> dtos)
    {
        if (dtos.Count == 0 || dtos.Count > MaxBulkSize)
        {
            return Problem(detail: $"Request must contain between 1 and {MaxBulkSize} categories", statusCode: StatusCodes.Status400BadRequest);
        }

        var names = dtos.Select(d => d.Name.Trim()).ToList();

        var duplicateInRequest = names.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1);
        if (duplicateInRequest is not null)
        {
            return Problem(detail: $"Category {duplicateInRequest.Key} appears more than once in the request", statusCode: StatusCodes.Status409Conflict);
        }

        var existingNames = await db.Categories
            .Where(c => names.Contains(c.Name))
            .Select(c => c.Name)
            .ToListAsync();
        if (existingNames.Count > 0)
        {
            return Problem(detail: $"Categories already exist: {string.Join(", ", existingNames)}", statusCode: StatusCodes.Status409Conflict);
        }

        var categories = dtos.Select(d => new Category { Name = d.Name.Trim(), Description = d.Description }).ToList();
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, categories.Select(ToDto).ToList());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Update(int id, UpdateCategoryDto dto)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null)
        {
            return Problem(detail: $"Category {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        var name = dto.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
        {
            return Problem(detail: $"Category {name} already exists", statusCode: StatusCodes.Status409Conflict);
        }

        category.Name = name;
        category.Description = dto.Description;
        await db.SaveChangesAsync();

        return ToDto(category);
    }

    [HttpPut("{id:int}/description")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> UpdateDescription(int id, UpdateDescriptionDto dto)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null)
        {
            return Problem(detail: $"Category {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        category.Description = dto.Description;
        await db.SaveChangesAsync();

        return ToDto(category);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null)
        {
            return Problem(detail: $"Category {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("by-name")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteByName([FromQuery] string name)
    {
        var trimmedName = name.Trim();
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Name == trimmedName);
        if (category is null)
        {
            return Problem(detail: $"Category {trimmedName} not found", statusCode: StatusCodes.Status404NotFound);
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Description);
}
