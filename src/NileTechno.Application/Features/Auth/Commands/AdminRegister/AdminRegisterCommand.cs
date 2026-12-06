using MediatR;
using NileTechno.Application.Common;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Application.Common.Models;
using NileTechno.Application.Features.Auth.DTOs;
using NileTechno.Domain.Entities;
using NileTechno.Domain.Enums;

namespace NileTechno.Application.Features.Auth.Commands.AdminRegister;

public record AdminRegisterCommand(string Email, string Password, string FullName) : IRequest<Result<int>>;

public class AdminRegisterCommandHandler : IRequestHandler<AdminRegisterCommand, Result<int>>
{
    private const int MinPasswordLength = 6;

    private readonly IAdminAccountStore _adminAccounts;
    private readonly ILoginSecretHasher _secretHasher;

    public AdminRegisterCommandHandler(IAdminAccountStore adminAccounts, ILoginSecretHasher secretHasher)
    {
        _adminAccounts = adminAccounts;
        _secretHasher = secretHasher;
    }

    public async Task<Result<int>> Handle(AdminRegisterCommand request, CancellationToken cancellationToken)
    {
        var email = EmailNormalizer.Normalize(request.Email);
        var fullName = (request.FullName ?? string.Empty).Trim();

        if (email.Length == 0 || !email.Contains('@') || email.StartsWith('@') || email.EndsWith('@'))
            return Result<int>.Failure("اكتب بريد إلكتروني صحيح.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
            return Result<int>.Failure($"كلمة المرور لازم تكون {MinPasswordLength} حروف على الأقل.");

        if (fullName.Length == 0)
            fullName = email.Split('@')[0];

        // Only the admin table is checked: the same e-mail may already have a customer account.
        if (await _adminAccounts.EmailExistsAsync(email, cancellationToken))
            return Result<int>.Failure("الإيميل ده مسجل بالفعل كحساب أدمن، جرّب تسجيل الدخول.");

        var account = new AdminAccount
        {
            Email = email,
            NormalizedEmail = email,
            FullName = fullName,
            AuthProvider = LoginAuthProvider.Password,
            EmailConfirmed = true,
            LoyaltyPoints = 0,
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = _secretHasher.Hash(account, request.Password);

        await _adminAccounts.AddAsync(account, cancellationToken);
        return Result<int>.Success(account.Id);
    }
}
