using System.Security.Claims;
using FoodOrdering.OrdersService.Clients;
using FoodOrdering.OrdersService.Data;
using FoodOrdering.OrdersService.Dtos;
using FoodOrdering.OrdersService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.OrdersService.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public class OrdersController(OrdersDbContext db, UsersClient usersClient, DishesClient dishesClient) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<OrderDto>>(StatusCodes.Status200OK)]
    public async Task<List<OrderDto>> GetAll()
    {
        return await db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.UserId,
                o.CreatedAt,
                o.TotalPrice,
                o.Status,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.DishId, i.DishName, i.Quantity, i.PriceAtOrder))
                    .ToList()))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDto(
                o.Id,
                o.UserId,
                o.CreatedAt,
                o.TotalPrice,
                o.Status,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.DishId, i.DishName, i.Quantity, i.PriceAtOrder))
                    .ToList()))
            .FirstOrDefaultAsync();

        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return order;
    }

    [HttpGet("user/{userId:int}")]
    [ProducesResponseType<List<OrderDto>>(StatusCodes.Status200OK)]
    public async Task<List<OrderDto>> GetByUser(int userId)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.UserId,
                o.CreatedAt,
                o.TotalPrice,
                o.Status,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.DishId, i.DishName, i.Quantity, i.PriceAtOrder))
                    .ToList()))
            .ToListAsync();
    }

    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
    {
        var userId = CurrentUserId();
        var authorization = Request.Headers.Authorization.ToString();
        var correlationId = Request.Headers["X-Correlation-Id"].ToString();

        var userExists = await usersClient.UserExistsAsync(userId, authorization, correlationId);
        if (userExists is null)
        {
            return Problem(detail: "Users service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        if (userExists == false)
        {
            return Problem(detail: $"User {userId} does not exist", statusCode: StatusCodes.Status400BadRequest);
        }

        // Enake jedi združimo v eno postavko, da za vsak unikatni DishId opravimo en HTTP klic.
        var groupedItems = dto.Items
            .GroupBy(i => i.DishId)
            .Select(g => new { DishId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var orderItems = new List<OrderItem>();
        foreach (var item in groupedItems)
        {
            var lookup = await dishesClient.GetDishAsync(item.DishId, authorization, correlationId);
            if (!lookup.ServiceAvailable)
            {
                return Problem(detail: "Dishes service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            if (lookup.Dish is null)
            {
                return Problem(detail: $"Dish {item.DishId} does not exist", statusCode: StatusCodes.Status400BadRequest);
            }
            if (!lookup.Dish.IsAvailable)
            {
                return Problem(detail: $"Dish {item.DishId} is currently unavailable", statusCode: StatusCodes.Status400BadRequest);
            }

            orderItems.Add(new OrderItem
            {
                DishId = lookup.Dish.Id,
                DishName = lookup.Dish.Name,
                Quantity = item.Quantity,
                PriceAtOrder = lookup.Dish.Price
            });
        }

        var order = new Order
        {
            UserId = userId,
            Items = orderItems,
            TotalPrice = CalculateTotal(orderItems)
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToDto(order));
    }

    [HttpPost("{id:int}/items")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OrderDto>> AddItem(int id, CreateOrderItemDto dto)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }
        if (order.UserId != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var lookup = await dishesClient.GetDishAsync(dto.DishId, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString());
        if (!lookup.ServiceAvailable)
        {
            return Problem(detail: "Dishes service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        if (lookup.Dish is null)
        {
            return Problem(detail: $"Dish {dto.DishId} does not exist", statusCode: StatusCodes.Status400BadRequest);
        }
        if (!lookup.Dish.IsAvailable)
        {
            return Problem(detail: $"Dish {dto.DishId} is currently unavailable", statusCode: StatusCodes.Status400BadRequest);
        }

        var existingItem = order.Items.FirstOrDefault(i => i.DishId == dto.DishId);
        if (existingItem is not null)
        {
            existingItem.Quantity += dto.Quantity;
            existingItem.DishName = lookup.Dish.Name;
            existingItem.PriceAtOrder = lookup.Dish.Price;
        }
        else
        {
            order.Items.Add(new OrderItem
            {
                DishId = lookup.Dish.Id,
                DishName = lookup.Dish.Name,
                Quantity = dto.Quantity,
                PriceAtOrder = lookup.Dish.Price
            });
        }

        order.TotalPrice = CalculateTotal(order.Items);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToDto(order));
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> UpdateStatus(int id, UpdateOrderStatusDto dto)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }
        if (order.UserId != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        order.Status = dto.Status;
        await db.SaveChangesAsync();

        return ToDto(order);
    }

    [HttpPut("{id:int}/items/{itemId:int}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> UpdateItemQuantity(int id, int itemId, UpdateOrderItemDto dto)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }
        if (order.UserId != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var item = order.Items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return Problem(detail: $"Order item {itemId} not found in order {id}", statusCode: StatusCodes.Status404NotFound);
        }

        item.Quantity = dto.Quantity;
        order.TotalPrice = CalculateTotal(order.Items);
        await db.SaveChangesAsync();

        return ToDto(order);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }
        if (order.UserId != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        db.Orders.Remove(order);
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:int}/items/{itemId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(int id, int itemId)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
        {
            return Problem(detail: $"Order {id} not found", statusCode: StatusCodes.Status404NotFound);
        }
        if (order.UserId != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var item = order.Items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return Problem(detail: $"Order item {itemId} not found in order {id}", statusCode: StatusCodes.Status404NotFound);
        }

        db.OrderItems.Remove(item);
        order.Items.Remove(item);
        order.TotalPrice = CalculateTotal(order.Items);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private int CurrentUserId() => int.Parse(User.FindFirstValue("sub")!);

    private static decimal CalculateTotal(IEnumerable<OrderItem> items) =>
        items.Sum(i => i.PriceAtOrder * i.Quantity);

    private static OrderDto ToDto(Order order) => new(
        order.Id,
        order.UserId,
        order.CreatedAt,
        order.TotalPrice,
        order.Status,
        order.Items
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDto(i.Id, i.DishId, i.DishName, i.Quantity, i.PriceAtOrder))
            .ToList());
}
