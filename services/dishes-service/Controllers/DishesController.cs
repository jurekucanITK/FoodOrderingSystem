using FoodOrdering.DishesService.Clients;
using FoodOrdering.DishesService.Data;
using FoodOrdering.DishesService.Dtos;
using FoodOrdering.DishesService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace FoodOrdering.DishesService.Controllers;

[ApiController]
[Route("api/dishes")]
[Authorize]
public class DishesController(DishesDbContext db, CategoriesClient categoriesClient, ReviewsClient reviewsClient) : ControllerBase
{
    private const int MaxBulkSize = 50;

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<List<DishDto>>(StatusCodes.Status200OK)]
    public async Task<List<DishDto>> GetAll()
    {
        return await db.Dishes
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new DishDto(d.Id, d.Name, d.Description, d.Price, d.CategoryId, d.IsAvailable))
            .ToListAsync();
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishDto>> GetById(int id)
    {
        var dish = await db.Dishes
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DishDto(d.Id, d.Name, d.Description, d.Price, d.CategoryId, d.IsAvailable))
            .FirstOrDefaultAsync();

        if (dish is null)
        {
            return Problem(detail: $"Dish {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return dish;
    }

    [AllowAnonymous]
    [HttpGet("category/{categoryId:int}")]
    [ProducesResponseType<List<DishDto>>(StatusCodes.Status200OK)]
    public async Task<List<DishDto>> GetByCategory(int categoryId)
    {
        return await db.Dishes
            .AsNoTracking()
            .Where(d => d.CategoryId == categoryId)
            .OrderBy(d => d.Id)
            .Select(d => new DishDto(d.Id, d.Name, d.Description, d.Price, d.CategoryId, d.IsAvailable))
            .ToListAsync();
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/rating")]
    [ProducesResponseType<DishRatingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DishRatingDto>> GetRating(int id)
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == id))
        {
            return Problem(detail: $"Dish {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        var rating = await reviewsClient.GetDishRatingAsync(id, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString());
        if (rating is null)
        {
            return Problem(detail: "Reviews service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return rating;
    }

    [HttpPost]
    [ProducesResponseType<DishDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DishDto>> Create(CreateDishDto dto)
    {
        var categoryExists = await categoriesClient.CategoryExistsAsync(dto.CategoryId, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString());
        if (categoryExists is null)
        {
            return Problem(detail: "Categories service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        if (categoryExists == false)
        {
            return Problem(detail: $"Category {dto.CategoryId} does not exist", statusCode: StatusCodes.Status400BadRequest);
        }

        var dish = new Dish
        {
            Name = dto.Name.Trim(),
            Description = dto.Description,
            Price = dto.Price,
            CategoryId = dto.CategoryId,
            IsAvailable = dto.IsAvailable
        };
        db.Dishes.Add(dish);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = dish.Id }, ToDto(dish));
    }

    [HttpPost("bulk")]
    [ProducesResponseType<List<DishDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<DishDto>>> CreateBulk(List<CreateDishDto> dtos)
    {
        if (dtos.Count == 0 || dtos.Count > MaxBulkSize)
        {
            return Problem(detail: $"Request must contain between 1 and {MaxBulkSize} dishes", statusCode: StatusCodes.Status400BadRequest);
        }

        // Vsako kategorijo preverimo samo enkrat, tudi če jo uporablja več jedi.
        foreach (var categoryId in dtos.Select(d => d.CategoryId).Distinct())
        {
            var categoryExists = await categoriesClient.CategoryExistsAsync(categoryId, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString());
            if (categoryExists is null)
            {
                return Problem(detail: "Categories service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            if (categoryExists == false)
            {
                return Problem(detail: $"Category {categoryId} does not exist", statusCode: StatusCodes.Status400BadRequest);
            }
        }

        var dishes = dtos.Select(d => new Dish
        {
            Name = d.Name.Trim(),
            Description = d.Description,
            Price = d.Price,
            CategoryId = d.CategoryId,
            IsAvailable = d.IsAvailable
        }).ToList();

        db.Dishes.AddRange(dishes);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, dishes.Select(ToDto).ToList());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DishDto>> Update(int id, UpdateDishDto dto)
    {
        var dish = await db.Dishes.FindAsync(id);
        if (dish is null)
        {
            return Problem(detail: $"Dish {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        var categoryExists = await categoriesClient.CategoryExistsAsync(dto.CategoryId, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString());
        if (categoryExists is null)
        {
            return Problem(detail: "Categories service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        if (categoryExists == false)
        {
            return Problem(detail: $"Category {dto.CategoryId} does not exist", statusCode: StatusCodes.Status400BadRequest);
        }

        dish.Name = dto.Name.Trim();
        dish.Description = dto.Description;
        dish.Price = dto.Price;
        dish.CategoryId = dto.CategoryId;
        dish.IsAvailable = dto.IsAvailable;
        await db.SaveChangesAsync();

        return ToDto(dish);
    }

    [HttpPut("{id:int}/availability")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishDto>> UpdateAvailability(int id, UpdateAvailabilityDto dto)
    {
        var dish = await db.Dishes.FindAsync(id);
        if (dish is null)
        {
            return Problem(detail: $"Dish {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        dish.IsAvailable = dto.IsAvailable!.Value;
        await db.SaveChangesAsync();

        return ToDto(dish);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var dish = await db.Dishes.FindAsync(id);
        if (dish is null)
        {
            return Problem(detail: $"Dish {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        db.Dishes.Remove(dish);
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("category/{categoryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteByCategory(int categoryId)
    {
        await db.Dishes
            .Where(d => d.CategoryId == categoryId)
            .ExecuteDeleteAsync();

        return NoContent();
    }

    private static DishDto ToDto(Dish d) => new(d.Id, d.Name, d.Description, d.Price, d.CategoryId, d.IsAvailable);
}
