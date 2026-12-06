using NileTechno.Application.Features.Auth.DTOs;
using NileTechno.Domain.Entities;

namespace NileTechno.Application.Common.Interfaces;

public interface IAuthSessionService
{
    Task<AuthResponseDto> IssueAsync(LoginAccount account, IList<string> roles, CancellationToken cancellationToken = default);

    /// <summary>Issues a session for an admin row (Ec_Admin) without touching the customer table.</summary>
    Task<AuthResponseDto> IssueAdminAsync(AdminAccount account, IList<string> roles, CancellationToken cancellationToken = default);
}
