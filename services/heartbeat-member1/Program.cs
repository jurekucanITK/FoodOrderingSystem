using FoodOrdering.HeartbeatService.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HeartbeatDbContext>(options => options
    .UseNpgsql(
        builder.Configuration.GetConnectionString("HeartbeatDb"),
        npgsql => npgsql.EnableRetryOnFailure()));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HeartbeatDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "HeartbeatService v1"));

app.MapControllers();

app.Run();
