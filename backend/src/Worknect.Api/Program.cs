
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Register API controllers
builder.Services.AddControllers();

// Register OpenAPI
builder.Services.AddOpenApi();

// Read database connection from configuration
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing."
    );

// Register PostgreSQL with Entity Framework Core
// Explicitly configure the migration assembly
builder.Services.AddDbContext<WorknectDbContext>(options =>
    options.UseNpgsql(
        connectionString,
        npgsqlOptions =>
            npgsqlOptions.MigrationsAssembly(
                typeof(WorknectDbContext).Assembly.FullName
            )
    )
);

var app = builder.Build();

// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

// Database health endpoint
app.MapGet("/health/database", async (WorknectDbContext db) =>
{
    try
    {
        var connected = await db.Database.CanConnectAsync();

        if (!connected)
        {
            return Results.Json(
                new { status = "Unhealthy", database = "Disconnected" },
                statusCode: 503
            );
        }

        return Results.Ok(new
        {
            status = "Healthy",
            database = "Connected",
            provider = "PostgreSQL"
        });
    }
    catch
    {
        return Results.Json(
            new { status = "Unhealthy", database = "Connection failed" },
            statusCode: 503
        );
    }
});

app.Run();
