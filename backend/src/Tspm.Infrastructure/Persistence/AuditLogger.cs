using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Tspm.Application.Common.Interfaces;
using Tspm.Domain.Entities;

namespace Tspm.Infrastructure.Persistence;

public class AuditLogger : IAuditLogger
{
    private readonly IAppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLogger(IAppDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public void Log(Guid actorId, Guid organizationId, string action, string message, string? targetType = null, Guid? targetId = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var impersonatorId = httpContext?.User?.FindFirstValue(ITokenService.ImpersonatorClaim);

        if (Guid.TryParse(impersonatorId, out var superAdminId))
            actorId = superAdminId;

        _db.AuditLog.Add(new AuditLogEntry
        {
            OrganizationId = organizationId,
            ActorId = actorId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Message = message,
            Timestamp = DateTime.UtcNow,
        });
    }
}
