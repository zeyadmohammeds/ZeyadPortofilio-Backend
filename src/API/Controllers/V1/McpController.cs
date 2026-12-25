using System.Text.Json;
using Portfolio.API.Mcp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Portfolio.API.Controllers.V1;

[ApiController]
[Route("mcp/legacy")]
[AllowAnonymous]
public sealed class McpController : ControllerBase
{
    private readonly PortfolioMcpServer _mcpServer;
    private readonly ILogger<McpController> _logger;

    public McpController(PortfolioMcpServer mcpServer, ILogger<McpController> logger)
    {
        _mcpServer = mcpServer;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> HandleMcpRequest(CancellationToken cancellationToken)
    {
        try
        {
            using var reader = new StreamReader(Request.Body);
            var body = await reader.ReadToEndAsync(cancellationToken);

            var request = JsonSerializer.Deserialize<JsonElement>(body);

            var method = request.TryGetProperty("method", out var methodProp) ? methodProp.GetString() : null;
            var id = request.TryGetProperty("id", out var idProp) ? idProp.GetRawText() : null;
            var parameters = request.TryGetProperty("params", out var paramsProp) ? paramsProp : default;

            if (string.IsNullOrEmpty(method))
            {
                return BadRequest(new { jsonrpc = "2.0", error = new { code = -32600, message = "Invalid Request" } });
            }

            object? result;
            try
            {
                result = method switch
                {
                    "getProfile" => await _mcpServer.GetProfile(
                        GetParam<bool>(parameters, "includeDetails", GetParam<bool>(parameters, "includeBio", true))),
                    "listSkills" => await _mcpServer.ListSkills(),
                    "listProjects" => await _mcpServer.ListProjects(
                        GetParam<string?>(parameters, "type"),
                        GetParam<string?>(parameters, "search"),
                        GetParam<int>(parameters, "page", 1),
                        GetParam<int>(parameters, "pageSize", 10)),
                    "getProject" => await _mcpServer.GetProject(
                        GetParam<Guid>(parameters, "id")),
                    "createProject" => await _mcpServer.CreateProject(
                        GetParam<string>(parameters, "name"),
                        GetParam<string>(parameters, "tagline"),
                        GetParam<string>(parameters, "description"),
                        GetParam<string>(parameters, "type"),
                        GetParam<string>(parameters, "stack"),
                        GetParam<int>(parameters, "year"),
                        GetParam<string?>(parameters, "url"),
                        GetParam<string?>(parameters, "repoName"),
                        GetParam<string?>(parameters, "imageUrl")),
                    "updateProject" => await _mcpServer.UpdateProject(
                        GetParam<Guid>(parameters, "id"),
                        GetParam<string>(parameters, "name"),
                        GetParam<string>(parameters, "tagline"),
                        GetParam<string>(parameters, "description"),
                        GetParam<string>(parameters, "type"),
                        GetParam<string>(parameters, "stack"),
                        GetParam<int>(parameters, "year"),
                        GetParam<string?>(parameters, "url"),
                        GetParam<string?>(parameters, "repoName"),
                        GetParam<string?>(parameters, "imageUrl")),
                    "deleteProject" => await _mcpServer.DeleteProject(
                        GetParam<Guid>(parameters, "id")),
                    "listEducation" => await _mcpServer.ListEducation(),
                    "listCertificates" => await _mcpServer.ListCertificates(
                        GetParam<string?>(parameters, "skill"),
                        GetParam<string?>(parameters, "search"),
                        GetParam<bool>(parameters, "verifiedOnly", false)),
                    "getCertificate" => await _mcpServer.GetCertificate(
                        GetParam<Guid>(parameters, "id")),
                    "createCertificate" => await _mcpServer.CreateCertificate(
                        GetParam<string>(parameters, "name"),
                        GetParam<string>(parameters, "issuer"),
                        GetParam<string?>(parameters, "credentialId"),
                        GetParam<string>(parameters, "issueDate", ""),
                        GetParam<string?>(parameters, "expiryDate"),
                        GetParam<string?>(parameters, "credentialUrl"),
                        GetParam<string?>(parameters, "imageUrl"),
                        GetParam<string?>(parameters, "description"),
                        GetParam<string?>(parameters, "skill"),
                        GetParam<bool>(parameters, "isVerified", true)),
                    "updateCertificate" => await _mcpServer.UpdateCertificate(
                        GetParam<Guid>(parameters, "id"),
                        GetParam<string>(parameters, "name"),
                        GetParam<string>(parameters, "issuer"),
                        GetParam<string?>(parameters, "credentialId"),
                        GetParam<string>(parameters, "issueDate", ""),
                        GetParam<string?>(parameters, "expiryDate"),
                        GetParam<string?>(parameters, "credentialUrl"),
                        GetParam<string?>(parameters, "imageUrl"),
                        GetParam<string?>(parameters, "description"),
                        GetParam<string?>(parameters, "skill"),
                        GetParam<bool>(parameters, "isVerified", true)),
                    "deleteCertificate" => await _mcpServer.DeleteCertificate(
                        GetParam<Guid>(parameters, "id")),
                    "submitContact" => await _mcpServer.SubmitContact(
                        GetParam<string>(parameters, "name"),
                        GetParam<string>(parameters, "email"),
                        GetParam<string>(parameters, "message")),
                    "getStats" => await _mcpServer.GetStats(),
                    _ => throw new KeyNotFoundException($"Unknown method: {method}")
                };
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    jsonrpc = "2.0",
                    id,
                    error = new { code = -32603, message = ex.Message }
                });
            }

            return Ok(new
            {
                jsonrpc = "2.0",
                id,
                result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MCP request failed");
            return StatusCode(500, new { jsonrpc = "2.0", error = new { code = -32603, message = ex.Message } });
        }
    }

    [HttpGet]
    public IActionResult GetCapabilities()
    {
        return Ok(new
        {
            jsonrpc = "2.0",
            capabilities = new
            {
                tools = new[]
                {
                    new { name = "getProfile", description = "Get portfolio profile information" },
                    new { name = "listSkills", description = "List skills grouped by category" },
                    new { name = "listProjects", description = "List all projects with filtering" },
                    new { name = "getProject", description = "Get a single project by ID" },
                    new { name = "createProject", description = "Create a new project (admin)" },
                    new { name = "updateProject", description = "Update an existing project (admin)" },
                    new { name = "deleteProject", description = "Delete a project (admin)" },
                    new { name = "listEducation", description = "List all education entries" },
                    new { name = "listCertificates", description = "List all certificates with filtering" },
                    new { name = "getCertificate", description = "Get a single certificate by ID" },
                    new { name = "createCertificate", description = "Create a new certificate (admin)" },
                    new { name = "updateCertificate", description = "Update a certificate (admin)" },
                    new { name = "deleteCertificate", description = "Delete a certificate (admin)" },
                    new { name = "submitContact", description = "Submit a contact form message" },
                    new { name = "getStats", description = "Get admin dashboard statistics (admin)" }
                }
            }
        });
    }

    private static T GetParam<T>(JsonElement parameters, string name, T defaultValue = default!)
    {
        if (parameters.ValueKind == JsonValueKind.Undefined || parameters.ValueKind == JsonValueKind.Null)
            return defaultValue;

        if (!parameters.TryGetProperty(name, out var prop))
            return defaultValue;

        if (prop.ValueKind == JsonValueKind.Null || prop.ValueKind == JsonValueKind.Undefined)
            return defaultValue;

        if (typeof(T) == typeof(Guid))
            return (T)(object)Guid.Parse(prop.GetString()!);
        if (typeof(T) == typeof(bool))
            return (T)(object)prop.GetBoolean();
        if (typeof(T) == typeof(int))
            return (T)(object)prop.GetInt32();
        if (typeof(T) == typeof(string))
            return (T)(object)prop.GetString()!;

        return defaultValue;
    }
}
