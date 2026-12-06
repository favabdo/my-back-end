using MediatR;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Application.Common.Models;
using NileTechno.Application.Features.Auth.DTOs;

namespace NileTechno.Application.Features.Auth.Commands.RefreshToken;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResponseDto>>
{
    private const string ExpiredError = "جلسة الدخول انتهت، برجاء تسجيل الدخول مرة أخرى.";

    private readonly IAuthSessionService _sessions;
    private readonly ILoginAccountStore _loginAccounts;
    private readonly IAdminAccountStore _adminAccounts;

    public RefreshTokenCommandHandler(
        IAuthSessionService sessions,
        ILoginAccountStore loginAccounts,
        IAdminAccountStore adminAccounts)
    {
        _sessions = sessions;
        _loginAccounts = loginAccounts;
        _adminAccounts = adminAccounts;
    }

    public async Task<Result<AuthResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var account = await _loginAccounts.FindByRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (account is not null)
        {
            if (account.RefreshTokenExpiresAtUtc is null || account.RefreshTokenExpiresAtUtc < DateTime.UtcNow)
                return Result<AuthResponseDto>.Failure(ExpiredError);

            if (account.IsBlocked)
                return Result<AuthResponseDto>.Failure("تم حظر هذا الحساب، تواصل مع الدعم الفني.");

            var response = await _sessions.IssueAsync(account, new List<string> { "User" }, cancellationToken);
            return Result<AuthResponseDto>.Success(response);
        }

        // Admin sessions (Ec_Admin) refresh through the same endpoint.
        var admin = await _adminAccounts.FindByRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (admin is null || admin.RefreshTokenExpiresAtUtc is null || admin.RefreshTokenExpiresAtUtc < DateTime.UtcNow)
            return Result<AuthResponseDto>.Failure(ExpiredError);

        if (admin.IsBlocked)
            return Result<AuthResponseDto>.Failure("تم إيقاف حساب الأدمن ده، تواصل مع الأدمن الرئيسي.");

        var adminResponse = await _sessions.IssueAdminAsync(admin, new List<string> { "Admin", "User" }, cancellationToken);
        return Result<AuthResponseDto>.Success(adminResponse);
    }
}
