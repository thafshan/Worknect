
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;
using Worknect.Api.Modules.Identity.Registration;
using Worknect.Api.Modules.Identity.Security;

namespace Worknect.Api.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddWorknectInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Database connection string is missing."
            );

        services.AddDbContext<WorknectDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions =>
                    npgsqlOptions.MigrationsAssembly(
                        typeof(WorknectDbContext).Assembly.FullName
                    )
            )
        );

        // Identity security services
        services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();

        // Identity registration services
        services.AddScoped<IRegistrationService, RegistrationService>();

        return services;
    }
}
