using FoodOrdering.OrdersService.Clients;
using FoodOrdering.OrdersService.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrdersDbContext>(options => options
    .UseNpgsql(
        builder.Configuration.GetConnectionString("OrdersDb"),
        npgsql => npgsql.EnableRetryOnFailure())
    .UseSeeding((context, _) => SeedData.Seed(context))
    .UseAsyncSeeding((context, _, cancellationToken) => SeedData.SeedAsync(context, cancellationToken)));

builder.Services.AddHttpClient<UsersClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["USERS_SERVICE_URL"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<DishesClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["DISHES_SERVICE_URL"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "OrdersService v1"));
app.MapControllers();

app.Run();
