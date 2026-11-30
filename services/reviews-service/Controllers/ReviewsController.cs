using FoodOrdering.ReviewsService.Clients;
using FoodOrdering.ReviewsService.Data;
using FoodOrdering.ReviewsService.Dtos;
using FoodOrdering.ReviewsService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FoodOrdering.ReviewsService.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController(ReviewsDbContext db, DishesClient dishesClient) : ControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> GetById(int id)
    {
        var review = await db.Reviews
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => ToDto(r))
            .FirstOrDefaultAsync();

        if (review is null)
        {
            return Problem(detail: $"Review {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return review;
    }

    [HttpGet("dish/{dishId:int}")]
    [ProducesResponseType<List<ReviewDto>>(StatusCodes.Status200OK)]
    public async Task<List<ReviewDto>> GetByDish(int dishId)
    {
        return await db.Reviews
            .AsNoTracking()
            .Where(r => r.DishId == dishId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => ToDto(r))
            .ToListAsync();
    }

    [HttpGet("user/{userId:int}")]
    [ProducesResponseType<List<ReviewDto>>(StatusCodes.Status200OK)]
    public async Task<List<ReviewDto>> GetByUser(int userId)
    {
        return await db.Reviews
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => ToDto(r))
            .ToListAsync();
    }

    [HttpGet("dish/{dishId:int}/average")]
    [ProducesResponseType<DishRatingDto>(StatusCodes.Status200OK)]
    public async Task<DishRatingDto> GetDishAverage(int dishId)
    {
        var rating = await db.Reviews
            .Where(r => r.DishId == dishId)
            .GroupBy(r => r.DishId)
            .Select(g => new DishRatingDto(g.Key, g.Average(r => (double)r.Rating), g.Count()))
            .FirstOrDefaultAsync();

        return rating ?? new DishRatingDto(dishId, null, 0);
    }

    [HttpPost]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewDto dto)
    {
        if (await db.Reviews.AnyAsync(r => r.UserId == dto.UserId && r.DishId == dto.DishId))
        {
            return DuplicateReview(dto.UserId, dto.DishId);
        }

        var dishExists = await dishesClient.DishExistsAsync(dto.DishId);
        if (dishExists is null)
        {
            return Problem(detail: "Dishes service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (dishExists == false)
        {
            return Problem(detail: $"Dish {dto.DishId} does not exist", statusCode: StatusCodes.Status400BadRequest);
        }

        var review = new Review
        {
            UserId = dto.UserId,
            DishId = dto.DishId,
            Rating = dto.Rating,
            Comment = dto.Comment
        };
        db.Reviews.Add(review);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return DuplicateReview(dto.UserId, dto.DishId);
        }

        return CreatedAtAction(nameof(GetById), new { id = review.Id }, ToDto(review));
    }

    [HttpPost("{id:int}/helpful")]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> MarkHelpful(int id)
    {
        var updatedRows = await db.Reviews
            .Where(r => r.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.HelpfulCount, r => r.HelpfulCount + 1));

        if (updatedRows == 0)
        {
            return Problem(detail: $"Review {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return await db.Reviews
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => ToDto(r))
            .FirstAsync();
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> Update(int id, UpdateReviewDto dto)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review is null)
        {
            return Problem(detail: $"Review {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        review.Rating = dto.Rating;
        review.Comment = dto.Comment;
        await db.SaveChangesAsync();

        return ToDto(review);
    }

    [HttpPut("{id:int}/comment")]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> UpdateComment(int id, UpdateCommentDto dto)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review is null)
        {
            return Problem(detail: $"Review {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        review.Comment = dto.Comment;
        await db.SaveChangesAsync();

        return ToDto(review);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var deletedRows = await db.Reviews
            .Where(r => r.Id == id)
            .ExecuteDeleteAsync();

        if (deletedRows == 0)
        {
            return Problem(detail: $"Review {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return NoContent();
    }

    [HttpDelete("user/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteByUser(int userId)
    {
        await db.Reviews
            .Where(r => r.UserId == userId)
            .ExecuteDeleteAsync();

        return NoContent();
    }

    private ObjectResult DuplicateReview(int userId, int dishId) =>
        Problem(detail: $"User {userId} has already reviewed dish {dishId}", statusCode: StatusCodes.Status409Conflict);

    private static ReviewDto ToDto(Review r) => new(
        r.Id, r.UserId, r.DishId, r.Rating, r.Comment, r.HelpfulCount, r.CreatedAt);
}
