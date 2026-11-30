using FoodOrdering.UsersService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.UsersService.Data;

public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var users = context.Set<User>();
        if (users.Any())
        {
            return;
        }

        users.AddRange(CreateUsers());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var users = context.Set<User>();
        if (await users.AnyAsync(cancellationToken))
        {
            return;
        }

        users.AddRange(CreateUsers());
        await context.SaveChangesAsync(cancellationToken);
    }

    private static List<User> CreateUsers() =>
    [
        new User
        {
            FirstName = "Ana",
            LastName = "Novak",
            Email = "ana.novak@example.com",
            PhoneNumber = "041123456",
            Address = "Slovenska cesta 10",
            City = "Ljubljana",
            PostalCode = "1000"
        },
        new User
        {
            FirstName = "Marko",
            LastName = "Horvat",
            Email = "marko.horvat@example.com",
            PhoneNumber = "031234567",
            Address = "Glavni trg 5",
            City = "Maribor",
            PostalCode = "2000"
        },
        new User
        {
            FirstName = "Eva",
            LastName = "Kovač",
            Email = "eva.kovac@example.com",
            PhoneNumber = "051345678",
            Address = "Prešernova ulica 3",
            City = "Celje",
            PostalCode = "3000"
        }
    ];
}
