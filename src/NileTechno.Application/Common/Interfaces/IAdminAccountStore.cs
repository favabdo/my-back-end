using NileTechno.Domain.Entities;

namespace NileTechno.Application.Common.Interfaces;

/// <summary>Store for the separate admin accounts table (Ec_Admin).</summary>
public interface IAdminAccountStore
{
    Task<AdminAccount?> FindByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<AdminAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<AdminAccount?> FindByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
    Task AddAsync(AdminAccount account, CancellationToken cancellationToken = default);
    Task UpdateAsync(AdminAccount account, CancellationToken cancellationToken = default);
}
