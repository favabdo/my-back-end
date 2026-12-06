using Microsoft.EntityFrameworkCore;
using NileTechno.Application.Common;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Domain.Entities;

namespace NileTechno.Infrastructure.Persistence;

public class AdminAccountStore : IAdminAccountStore
{
    private readonly ApplicationDbContext _db;

    public AdminAccountStore(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<AdminAccount?> FindByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.AdminAccounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<AdminAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = EmailNormalizer.Normalize(email);
        return _db.AdminAccounts.FirstOrDefaultAsync(a => a.NormalizedEmail == normalized, cancellationToken);
    }

    public Task<AdminAccount?> FindByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default) =>
        _db.AdminAccounts.FirstOrDefaultAsync(a => a.RefreshToken == refreshToken, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = EmailNormalizer.Normalize(email);
        return _db.AdminAccounts.AnyAsync(a => a.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task AddAsync(AdminAccount account, CancellationToken cancellationToken = default)
    {
        account.Email = EmailNormalizer.Normalize(account.Email);
        account.NormalizedEmail = account.Email;
        _db.AdminAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AdminAccount account, CancellationToken cancellationToken = default)
    {
        account.Email = EmailNormalizer.Normalize(account.Email);
        account.NormalizedEmail = account.Email;
        account.UpdatedAt = DateTime.UtcNow;
        _db.AdminAccounts.Update(account);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
