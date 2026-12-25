using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Common;
using Portfolio.Application.Interfaces;
using Portfolio.Domain.Entities;

namespace Portfolio.Application.Certificates;

public sealed record CertificateDto(
    Guid Id,
    string Name,
    string Issuer,
    string? CredentialId,
    DateOnly IssueDate,
    DateOnly? ExpiryDate,
    string? CredentialUrl,
    string? ImageUrl,
    string? Description,
    string? Skill,
    bool IsVerified,
    DateTime CreatedAtUtc);

public sealed record GetCertificatesQuery(
    string? Skill = null,
    string? Search = null,
    bool VerifiedOnly = false) : IRequest<IReadOnlyCollection<CertificateDto>>;

public sealed record GetCertificateByIdQuery(Guid Id) : IRequest<CertificateDto>;

public sealed record UpsertCertificateCommand(
    Guid? Id,
    string Name,
    string Issuer,
    string? CredentialId,
    DateOnly IssueDate,
    DateOnly? ExpiryDate,
    string? CredentialUrl,
    string? ImageUrl,
    string? Description,
    string? Skill,
    bool IsVerified) : IRequest<CertificateDto>;

public sealed record DeleteCertificateCommand(Guid Id) : IRequest;

public sealed class CertificateProfile : Profile
{
    public CertificateProfile() => CreateMap<Certificate, CertificateDto>();
}

public sealed class CertificateHandlers(
    IRepository<Certificate> certificates,
    IUnitOfWork unitOfWork,
    IMapper mapper)
    : IRequestHandler<GetCertificatesQuery, IReadOnlyCollection<CertificateDto>>,
      IRequestHandler<GetCertificateByIdQuery, CertificateDto>,
      IRequestHandler<UpsertCertificateCommand, CertificateDto>,
      IRequestHandler<DeleteCertificateCommand>
{
    public async Task<IReadOnlyCollection<CertificateDto>> Handle(GetCertificatesQuery request, CancellationToken cancellationToken)
    {
        var query = certificates.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Skill))
            query = query.Where(x => x.Skill.Contains(request.Skill));

        if (request.VerifiedOnly)
            query = query.Where(x => x.IsVerified);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.Name.Contains(request.Search) ||
                x.Issuer.Contains(request.Search) ||
                x.Skill.Contains(request.Search) ||
                x.Description.Contains(request.Search));
        }

        query = query.OrderByDescending(x => x.IssueDate);

        var items = await query.ToListAsync(cancellationToken);
        return mapper.Map<IReadOnlyCollection<CertificateDto>>(items)!;
    }

    public async Task<CertificateDto> Handle(GetCertificateByIdQuery request, CancellationToken cancellationToken)
    {
        var certificate = await certificates.Query().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Certificate not found.");
        return mapper.Map<CertificateDto>(certificate)!;
    }

    public async Task<CertificateDto> Handle(UpsertCertificateCommand request, CancellationToken cancellationToken)
    {
        Certificate entity;
        if (request.Id.HasValue)
        {
            entity = await certificates.GetByIdAsync(request.Id.Value, cancellationToken)
                ?? throw new KeyNotFoundException("Certificate not found.");
            entity.UpdatedAtUtc = DateTime.UtcNow;
        }
        else
        {
            entity = new Certificate();
            await certificates.AddAsync(entity, cancellationToken);
        }

        entity.Name = request.Name;
        entity.Issuer = request.Issuer;
        entity.CredentialId = request.CredentialId;
        entity.IssueDate = request.IssueDate;
        entity.ExpiryDate = request.ExpiryDate;
        entity.CredentialUrl = request.CredentialUrl;
        entity.ImageUrl = request.ImageUrl;
        entity.Description = request.Description;
        entity.Skill = request.Skill;
        entity.IsVerified = request.IsVerified;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<CertificateDto>(entity)!;
    }

    public async Task<Unit> Handle(DeleteCertificateCommand request, CancellationToken cancellationToken)
    {
        var entity = await certificates.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Certificate not found.");
        entity.IsDeleted = true;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        certificates.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
