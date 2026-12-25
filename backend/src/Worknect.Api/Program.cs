using Worknect.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Register API services
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register Worknect infrastructure
builder.Services.AddWorknectInfrastructure(
    builder.Configuration
);

var app = builder.Build();

// Development API documentation
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Configure HTTP pipeline
app.UseHttpsRedirection();

app.MapControllers();

// Register Worknect health endpoints
app.MapWorknectHealthEndpoints();

app.Run();