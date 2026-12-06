using MediatR;
using NileTechno.Application.Common;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Application.Common.Models;
using NileTechno.Application.Features.Auth.DTOs;
using NileTechno.Domain.Enums;

namespace NileTechno.Application.Features.Auth.Commands.AdminLogin;

public record AdminLoginCommand(string Email, string Password) : IRequest<Result<AuthResponseDto>>;

public class AdminLoginCommandHandler : IRequestHandler<AdminLoginCommand, Result<AuthResponseDto>>
{
    private readonly IAdminAccountStore _adminAccounts;
    private readonly ILoginSecretHasher _secretHasher;
    private readonly IAuthSessionService _sessions;

    public AdminLoginCommandHandler(
        IAdminAccountStore adminAccounts,
        ILoginSecretHasher secretHasher,
        IAuthSessionService sessions)
    {
        _adminAccounts = adminAccounts;
        _secretHasher = secretHasher;
        _sessions = sessions;
    }

    public async Task<Result<AuthResponseDto>> Handle(AdminLoginCommand request, CancellationToken cancellationToken)
    {
        var email = EmailNormalizer.Normalize(request.Email);
        const string genericError = "البريد الإلكتروني أو كلمة المرور غير صحيحة.";

        var account = await _adminAccounts.FindByEmailAsync(email, cancellationToken);
        if (account is null)
            return Result<AuthResponseDto>.Failure(genericError);

        if (account.AuthProvider == LoginAuthProvider.Google)
            return Result<AuthResponseDto>.Failure("حساب الأدمن ده متسجّل بجوجل ومن غير كلمة مرور.");

        if (account.IsBlocked)
            return Result<AuthResponseDto>.Failure("تم إيقاف حساب الأدمن ده، تواصل مع الأدمن الرئيسي.");

        if (!_secretHasher.Verify(account, request.Password))
            return Result<AuthResponseDto>.Failure(genericError);

        account.EmailConfirmed = true;
        var response = await _sessions.IssueAdminAsync(account, new List<string> { "Admin", "User" }, cancellationToken);
        return Result<AuthResponseDto>.Success(response);
    }
}
