using FoodOrdering.UsersService.Clients;
using FoodOrdering.UsersService.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["JWT_SECRET"];
if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException("JWT_SECRET is not set or is shorter than 32 characters.");
}

builder.Services.AddDbContext<UsersDbContext>(options => options
    .UseNpgsql(
        builder.Configuration.GetConnectionString("UsersDb"),
        npgsql => npgsql.EnableRetryOnFailure())
    .UseSeeding((context, _) => SeedData.Seed(context))
    .UseAsyncSeeding((context, _, cancellationToken) => SeedData.SeedAsync(context, cancellationToken)));

builder.Services.AddHttpClient<CartClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CART_SERVICE_URL"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "UsersService v1"));
app.MapControllers();

app.Run();
