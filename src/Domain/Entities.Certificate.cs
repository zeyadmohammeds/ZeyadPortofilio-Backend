using Portfolio.Domain.Common;

namespace Portfolio.Domain.Entities;

public sealed class Certificate : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string? CredentialId { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? CredentialUrl { get; set; }
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }
    public string? Skill { get; set; }
    public bool IsVerified { get; set; }
}
