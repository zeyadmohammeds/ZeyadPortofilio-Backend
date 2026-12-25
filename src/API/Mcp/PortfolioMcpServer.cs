using System.Text.Json;
using System.Text.Json.Serialization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using Portfolio.Application.Common;
using Portfolio.Application.Certificates;
using Portfolio.Application.Education;
using Portfolio.Application.Projects;
using Portfolio.Application.Contact;
using Portfolio.Domain.Enums;
using System.ComponentModel;

namespace Portfolio.API.Mcp;

[McpServerToolType]
public class PortfolioMcpServer
{
    private readonly IMediator _mediator;

    public PortfolioMcpServer(IMediator mediator)
    {
        _mediator = mediator;
    }

    // ==================== PROFILE ====================

    [McpServerTool, Description("Get the portfolio profile: name, title, location, bio, skills, availability, and contact info.")]
    public async Task<string> GetProfile([Description("Include detailed bio and skills")] bool includeDetails = true)
    {
        var profile = new
        {
            name = "Zeyad Mohammed",
            title = "Junior Full-Stack Engineer",
            location = "Cairo, Egypt",
            email = "zeyad.shosha@outlook.com",
            github = "https://github.com/zeyadmohammeds",
            pitch = "I design and ship resilient web platforms — from Postgres schemas to pixel-tight UI.",
            bio = includeDetails ? "I focus on architecture, reliability, and developer experience to keep product velocity high. I build full-stack applications with ASP.NET Core, React, and SQL Server, and I enjoy creating interactive 3D experiences and developer tools." : null,
            skills = new[]
            {
                "ASP.NET Core", "C#", "Entity Framework Core", "React 19", "TypeScript",
                "TanStack Router", "Tailwind CSS", "PostgreSQL", "SQL Server", "JWT Authentication",
                "Three.js", "Docker", "Git", "CI/CD"
            },
            availability = "Open to junior IC roles · Egypt/Remote",
            portfolioUrl = "http://localhost:8080",
            apiUrl = "http://localhost:5098"
        };
        return JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("List all skills and technologies the portfolio owner works with, grouped by category.")]
    public async Task<string> ListSkills()
    {
        var skills = new
        {
            backend = new[] { "ASP.NET Core", "C# 13", "Entity Framework Core", "SQL Server", "MediatR", "JWT", "BCrypt" },
            frontend = new[] { "React 19", "TypeScript", "TanStack Router", "Tailwind CSS v4", "Framer Motion", "Zustand", "TanStack Query", "React Hook Form", "Zod" },
            devops = new[] { "Docker", "GitHub Actions", "Vercel", "RunASP", "Nginx", "CI/CD" },
            tools = new[] { "Git", "VS Code", "Swagger/OpenAPI", "MCP (Model Context Protocol)", "Three.js", "React Three Fiber" },
            databases = new[] { "SQL Server", "PostgreSQL", "In-Memory (dev)", "Redis" }
        };
        return JsonSerializer.Serialize(skills, new JsonSerializerOptions { WriteIndented = true });
    }

    // ==================== PROJECTS ====================

    [McpServerTool, Description("List all projects with optional filtering by type and search query.")]
    public async Task<string> ListProjects(
        [Description("Filter by project type: frontend, backend, fullstack, mobile")] string? type = null,
        [Description("Search query to match against project name, tagline, or stack")] string? search = null,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Page size (default: 10)")] int pageSize = 10)
    {
        var result = await _mediator.Send(new GetProjectsQuery(type, search, page, pageSize, "createdAt", true));
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Get a single project by its unique ID.")]
    public async Task<string> GetProject(
        [Description("The unique identifier (GUID) of the project")] Guid id)
    {
        try
        {
            var result = await _mediator.Send(new GetProjectByIdQuery(id));
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    [McpServerTool, Description("Create a new project entry in the portfolio (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> CreateProject(
        [Description("Project name/title")] string name,
        [Description("Short tagline describing the project")] string tagline,
        [Description("Full project description")] string description,
        [Description("Project type: frontend, backend, fullstack, or mobile")] string type,
        [Description("Comma-separated list of technologies used")] string stack,
        [Description("Year the project was deployed")] int year,
        [Description("Live URL (optional)")] string? url = null,
        [Description("GitHub repository name/slug (optional, e.g. zeyadmohammeds/my-repo)")] string? repoName = null,
        [Description("Image URL (optional)")] string? imageUrl = null)
    {
        var projectType = Enum.TryParse<ProjectType>(type, true, out var parsed) ? parsed : ProjectType.Fullstack;
        var stackList = stack.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();

        var command = new UpsertProjectCommand(
            Guid.NewGuid(), name, tagline, description, projectType.ToString(), stackList.ToArray(), year, url, repoName ?? string.Empty, "{}", imageUrl);

        var result = await _mediator.Send(command);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Update an existing project (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> UpdateProject(
        [Description("The unique identifier (GUID) of the project to update")] Guid id,
        [Description("Project name/title")] string name,
        [Description("Short tagline describing the project")] string tagline,
        [Description("Full project description")] string description,
        [Description("Project type: frontend, backend, fullstack, or mobile")] string type,
        [Description("Comma-separated list of technologies used")] string stack,
        [Description("Year the project was deployed")] int year,
        [Description("Live URL (optional)")] string? url = null,
        [Description("GitHub repository name/slug (optional)")] string? repoName = null,
        [Description("Image URL (optional)")] string? imageUrl = null)
    {
        var projectType = Enum.TryParse<ProjectType>(type, true, out var parsed) ? parsed : ProjectType.Fullstack;
        var stackList = stack.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();

        var command = new UpsertProjectCommand(id, name, tagline, description, projectType.ToString(), stackList.ToArray(), year, url, repoName ?? string.Empty, "{}", imageUrl);

        var result = await _mediator.Send(command);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Delete a project from the portfolio (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> DeleteProject(
        [Description("The unique identifier (GUID) of the project to delete")] Guid id)
    {
        await _mediator.Send(new DeleteProjectCommand(id));
        return JsonSerializer.Serialize(new { success = true, message = "Project deleted successfully" }, new JsonSerializerOptions { WriteIndented = true });
    }

    // ==================== CERTIFICATES (ADVANCED) ====================

    [McpServerTool, Description("List all certificates with optional filtering by skill and verified status.")]
    public async Task<string> ListCertificates(
        [Description("Filter by skill (e.g. React, Azure, AWS)")] string? skill = null,
        [Description("Search query to match against name, issuer, or skill")] string? search = null,
        [Description("Show only verified certificates")] bool verifiedOnly = false)
    {
        var result = await _mediator.Send(new GetCertificatesQuery(skill, search, verifiedOnly));
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Get a single certificate by its unique ID.")]
    public async Task<string> GetCertificate(
        [Description("The unique identifier (GUID) of the certificate")] Guid id)
    {
        try
        {
            var result = await _mediator.Send(new GetCertificateByIdQuery(id));
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    [McpServerTool, Description("Create a new certificate entry (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> CreateCertificate(
        [Description("Certificate name/title")] string name,
        [Description("Issuing organization")] string issuer,
        [Description("Credential or certificate ID (optional)")] string? credentialId = null,
        [Description("Issue date (YYYY-MM-DD)")] string issueDate = "",
        [Description("Expiry date YYYY-MM-DD (optional)")] string? expiryDate = null,
        [Description("URL to verify the credential (optional)")] string? credentialUrl = null,
        [Description("Image/badge URL (optional)")] string? imageUrl = null,
        [Description("Short description of what the certificate covers")] string? description = null,
        [Description("Primary skill or technology (e.g. React, Azure)")] string? skill = null,
        [Description("Whether the certificate is verified")] bool isVerified = true)
    {
        DateOnly parsedIssueDate;
        if (!DateOnly.TryParse(issueDate, out parsedIssueDate))
            parsedIssueDate = DateOnly.FromDateTime(DateTime.UtcNow);

        DateOnly? parsedExpiryDate = null;
        if (!string.IsNullOrWhiteSpace(expiryDate) && DateOnly.TryParse(expiryDate, out var exp))
            parsedExpiryDate = exp;

        var command = new UpsertCertificateCommand(
            Guid.NewGuid(), name, issuer, credentialId, parsedIssueDate, parsedExpiryDate,
            credentialUrl, imageUrl, description, skill, isVerified);

        var result = await _mediator.Send(command);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Update an existing certificate (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> UpdateCertificate(
        [Description("The unique identifier (GUID) of the certificate to update")] Guid id,
        [Description("Certificate name/title")] string name,
        [Description("Issuing organization")] string issuer,
        [Description("Credential or certificate ID (optional)")] string? credentialId = null,
        [Description("Issue date (YYYY-MM-DD)")] string issueDate = "",
        [Description("Expiry date YYYY-MM-DD (optional)")] string? expiryDate = null,
        [Description("URL to verify the credential (optional)")] string? credentialUrl = null,
        [Description("Image/badge URL (optional)")] string? imageUrl = null,
        [Description("Short description of what the certificate covers")] string? description = null,
        [Description("Primary skill or technology (e.g. React, Azure)")] string? skill = null,
        [Description("Whether the certificate is verified")] bool isVerified = true)
    {
        DateOnly parsedIssueDate;
        if (!DateOnly.TryParse(issueDate, out parsedIssueDate))
            parsedIssueDate = DateOnly.FromDateTime(DateTime.UtcNow);

        DateOnly? parsedExpiryDate = null;
        if (!string.IsNullOrWhiteSpace(expiryDate) && DateOnly.TryParse(expiryDate, out var exp))
            parsedExpiryDate = exp;

        var command = new UpsertCertificateCommand(
            id, name, issuer, credentialId, parsedIssueDate, parsedExpiryDate,
            credentialUrl, imageUrl, description, skill, isVerified);

        var result = await _mediator.Send(command);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool, Description("Delete a certificate from the portfolio (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> DeleteCertificate(
        [Description("The unique identifier (GUID) of the certificate to delete")] Guid id)
    {
        await _mediator.Send(new DeleteCertificateCommand(id));
        return JsonSerializer.Serialize(new { success = true, message = "Certificate deleted successfully" }, new JsonSerializerOptions { WriteIndented = true });
    }

    // ==================== EDUCATION ====================

    [McpServerTool, Description("List all education entries.")]
    public async Task<string> ListEducation()
    {
        var result = await _mediator.Send(new GetEducationQuery());
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    // ==================== CONTACT ====================

    [McpServerTool, Description("Submit a contact form message.")]
    public async Task<string> SubmitContact(
        [Description("Sender's full name")] string name,
        [Description("Sender's email address")] string email,
        [Description("Message content")] string message)
    {
        var command = new SubmitContactCommand(name, email, message);
        var result = await _mediator.Send(command);
        return JsonSerializer.Serialize(new { success = true, id = result, message = "Contact message submitted" }, new JsonSerializerOptions { WriteIndented = true });
    }

    // ==================== ADMIN STATS ====================

    [McpServerTool, Description("Get admin dashboard statistics (requires admin privileges).")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<string> GetStats()
    {
        var projects = await _mediator.Send(new GetProjectsQuery(null, null, 1, 1));
        var education = await _mediator.Send(new GetEducationQuery());
        var certificates = await _mediator.Send(new GetCertificatesQuery());
        var contacts = await _mediator.Send(new GetContactsQuery());

        var stats = new
        {
            projects = projects.TotalCount,
            education = education.Count,
            certificates = certificates.Count,
            contacts = contacts.Count,
            generatedAt = DateTime.UtcNow
        };

        return JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
    }
}
