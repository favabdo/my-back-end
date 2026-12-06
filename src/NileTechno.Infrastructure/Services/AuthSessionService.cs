using Microsoft.Extensions.Configuration;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Application.Features.Auth.DTOs;
using NileTechno.Domain.Entities;

namespace NileTechno.Infrastructure.Services;

public class AuthSessionService : IAuthSessionService
{
    private readonly ITokenService _tokenService;
    private readonly ILoginAccountStore _loginAccounts;
    private readonly IAdminAccountStore _adminAccounts;
    private readonly IConfiguration _configuration;
    private readonly IAdminRoleProvider _adminRoles;

    public AuthSessionService(
        ITokenService tokenService,
        ILoginAccountStore loginAccounts,
        IAdminAccountStore adminAccounts,
        IConfiguration configuration,
        IAdminRoleProvider adminRoles)
    {
        _tokenService = tokenService;
        _loginAccounts = loginAccounts;
        _adminAccounts = adminAccounts;
        _configuration = configuration;
        _adminRoles = adminRoles;
    }

    public async Task<AuthResponseDto> IssueAsync(LoginAccount account, IList<string> roles, CancellationToken cancellationToken = default)
    {
        roles = _adminRoles.ResolveRoles(account.Email);
        var tokens = _tokenService.GenerateTokens(account.Id, account.Email, account.FullName, roles);
        var refreshExpiryDays = RefreshExpiryDays;

        account.RefreshToken = tokens.RefreshToken;
        account.RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(refreshExpiryDays);
        account.LastLoginAt = DateTime.UtcNow;
        await _loginAccounts.UpdateAsync(account, cancellationToken);

        return BuildResponse(account.Id, account.Email, account.FullName, tokens, roles,
            account.LoyaltyPoints, account.Phone, account.CreatedAt, account.AuthProvider);
    }

    public async Task<AuthResponseDto> IssueAdminAsync(AdminAccount account, IList<string> roles, CancellationToken cancellationToken = default)
    {
        // Configuration-listed admins stay MainAdmin; everyone else keeps the admin roles
        // requested by the admin login handler (Admin + User).
        var configured = _adminRoles.ResolveRoles(account.Email);
        roles = configured.Contains("Admin") ? configured : roles;

        var tokens = _tokenService.GenerateTokens(account.Id, account.Email, account.FullName, roles);
        var refreshExpiryDays = RefreshExpiryDays;

        account.RefreshToken = tokens.RefreshToken;
        account.RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(refreshExpiryDays);
        account.LastLoginAt = DateTime.UtcNow;
        await _adminAccounts.UpdateAsync(account, cancellationToken);

        return BuildResponse(account.Id, account.Email, account.FullName, tokens, roles,
            account.LoyaltyPoints, account.Phone, account.CreatedAt, account.AuthProvider);
    }

    private int RefreshExpiryDays =>
        _configuration.GetSection("Jwt").GetValue<int>("RefreshTokenExpiryDays", 30);

    private static AuthResponseDto BuildResponse(
        int id, string email, string fullName, AuthTokenResult tokens, IList<string> roles,
        int loyaltyPoints, string? phone, DateTime createdAt, string authProvider) =>
        new()
        {
            UserId = id,
            Email = email,
            FullName = fullName,
            Roles = roles,
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            RefreshToken = tokens.RefreshToken,
            LoyaltyPoints = loyaltyPoints,
            Phone = phone,
            CreatedAt = createdAt,
            AuthProvider = authProvider
        };
}
