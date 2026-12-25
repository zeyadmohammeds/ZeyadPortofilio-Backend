using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Application.Interfaces;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Persistence;
using Portfolio.Infrastructure.Services;

namespace Portfolio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var useInMemory = configuration.GetValue<bool>("Database:UseInMemory");
        if (useInMemory)
        {
            services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("portfolio-dev"));
        }
        else
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                // No database configured (e.g. fresh deploy): run on the in-memory
                // database with seeded demo data instead of crashing at startup.
                // Configure ConnectionStrings:DefaultConnection for persistent data.
                Console.Error.WriteLine(
                    "[Portfolio] ConnectionStrings:DefaultConnection is not configured — " +
                    "falling back to the in-memory database. Set the connection string for persistent data.");
                services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("portfolio"));
            }
            else
            {
                services.AddDbContext<AppDbContext>(opt => opt.UseSqlServer(connectionString));
            }
        }
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IEmailService, ConsoleEmailService>();

        return services;
    }
}
