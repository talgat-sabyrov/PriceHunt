using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PriceHunt.Api.Hubs;
using PriceHunt.Business;
using PriceHunt.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"])
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddBusinessLayer(builder.Configuration);
var connectionString = builder.Configuration.GetConnectionString("PriceHunt") ?? "Data Source=pricehunt.db";
builder.Services.AddDataLayer(connectionString);

var app = builder.Build();

// Apply any EF migrations that are not in the database yet, before the API starts serving requests.
var dbFactory = app.Services.GetRequiredService<IDbContextFactory<PriceHuntDbContext>>();
await using (var db = await dbFactory.CreateDbContextAsync())
{
    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    if (pending.Count == 0)
    {
        app.Logger.LogInformation("Database is up to date, no migrations to apply.");
    }
    else
    {
        app.Logger.LogInformation("Applying {Count} pending migration(s): {Migrations}",
            pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync();
        app.Logger.LogInformation("Database migrations applied.");
    }
}

app.UseCors();

app.MapControllers();
app.MapHub<SearchHub>("/hubs/search");

app.Run();
