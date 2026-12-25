using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Application.Interfaces;
using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await context.Database.EnsureCreatedAsync(cancellationToken);
        }

        const string adminEmail = "zeyad.shosha@outlook.com";
        if (!await context.AdminUsers.AnyAsync(x => x.Email == adminEmail, cancellationToken))
        {
            context.AdminUsers.Add(new AdminUser
            {
                Email = adminEmail,
                PasswordHash = passwordHasher.Hash("admin1234"),
                Role = "Admin",
                IsActive = true
            });
        }

        if (!await context.Projects.AnyAsync(cancellationToken))
        {
            context.Projects.AddRange(
                new Project
                {
                    Name = "Dev Interactive Studio",
                    Tagline = "Interactive developer platform",
                    Description = "Enterprise-ready project for portfolio demonstration",
                    Type = Domain.Enums.ProjectType.Fullstack,
                    Stack = "ASP.NET Core,React,SQL Server",
                    Year = 2026,
                    RepoName = "dev-interactive-studio",
                    MetricsJson = "{\"requestsPerDay\":12000}"
                });
        }

        if (!await context.Certificates.AnyAsync(cancellationToken))
        {
            context.Certificates.AddRange(
                new Certificate
                {
                    Name = "AWS Certified Cloud Practitioner",
                    Issuer = "Amazon Web Services",
                    CredentialId = "CLF-C02-001",
                    IssueDate = new DateOnly(2025, 6, 15),
                    ExpiryDate = new DateOnly(2028, 6, 15),
                    CredentialUrl = "https://www.credly.com/badges/zeyad-aws-cloud-practitioner",
                    ImageUrl = "/images/certificates/aws-cloud-practitioner.png",
                    Description = "Foundational cloud knowledge covering AWS core services, security, architecture, and billing.",
                    Skill = "Cloud Computing",
                    IsVerified = true
                },
                new Certificate
                {
                    Name = "Microsoft Certified: Azure Developer Associate",
                    Issuer = "Microsoft",
                    CredentialId = "AZ-204-002",
                    IssueDate = new DateOnly(2025, 8, 20),
                    CredentialUrl = "https://www.credly.com/badges/zeyad-azure-developer",
                    ImageUrl = "/images/certificates/azure-developer.png",
                    Description = "Developing solutions for Microsoft Azure including compute, storage, security, and monitoring.",
                    Skill = "Microsoft Azure",
                    IsVerified = true
                },
                new Certificate
                {
                    Name = "React Developer Certification",
                    Issuer = "Meta",
                    CredentialId = "META-REACT-003",
                    IssueDate = new DateOnly(2026, 1, 10),
                    CredentialUrl = "https://www.credly.com/badges/zeyad-react-developer",
                    ImageUrl = "/images/certificates/meta-react.png",
                    Description = "Building modern user interfaces with React, hooks, context, and performance optimization.",
                    Skill = "React",
                    IsVerified = true
                },
                new Certificate
                {
                    Name = "ASP.NET Core Web API",
                    Issuer = "Pluralsight",
                    CredentialId = "PLURALSIGHT-ASPNET-004",
                    IssueDate = new DateOnly(2026, 3, 5),
                    CredentialUrl = "https://www.pluralsight.com/credentials/zeyad-aspnet-core",
                    ImageUrl = "/images/certificates/aspnet-core.png",
                    Description = "Designing and building RESTful APIs with ASP.NET Core, Entity Framework Core, and JWT authentication.",
                    Skill = "ASP.NET Core",
                    IsVerified = true
                }
            );
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
