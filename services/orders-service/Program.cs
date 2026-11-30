using FoodOrdering.OrdersService.Clients;

var builder = WebApplication.CreateBuilder(args);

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

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "OrdersService v1"));
app.MapControllers();

app.Run();
