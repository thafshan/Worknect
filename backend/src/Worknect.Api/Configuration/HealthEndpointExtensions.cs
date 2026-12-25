using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;

namespace Worknect.Api.Configuration;

public static class HealthEndpointExtensions
{
    public static IEndpointRouteBuilder MapWorknectHealthEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/health/database",
            async (WorknectDbContext db) =>
            {
                try
                {
                    var connected =
                        await db.Database.CanConnectAsync();

                    if (!connected)
                    {
                        return Results.Json(
                            new
                            {
                                status = "Unhealthy",
                                database = "Disconnected"
                            },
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
                        new
                        {
                            status = "Unhealthy",
                            database = "Connection failed"
                        },
                        statusCode: 503
                    );
                }
            }
        );

        return endpoints;
    }
}
