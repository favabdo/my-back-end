using Microsoft.AspNetCore.Mvc;
using NileTechno.Application.Features.Auth.Commands.AdminLogin;
using NileTechno.Application.Features.Auth.Commands.AdminRegister;
using NileTechno.Application.Features.Auth.Commands.Login;

namespace NileTechno.API.Controllers;

/// <summary>
/// Admin accounts live in their own table (Ec_Admin), so the same e-mail can be
/// registered as a customer and as an admin with different passwords.
/// Storefront login (/api/auth/login) never grants admin roles.
/// </summary>
[Route("api/auth/admin")]
public class AdminAuthController : ApiControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(AdminRegisterCommand command)
    {
        var result = await Mediator.Send(command);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors });

        // تسجيل دخول تلقائي كأدمن فور إنشاء الحساب
        var login = await Mediator.Send(new AdminLoginCommand(command.Email, command.Password));
        if (login.Succeeded && login.Data is not null)
            return Ok(login.Data);

        return Ok(new { message = "تم إنشاء حساب الأدمن بنجاح. تقدر تسجّل الدخول دلوقتي.", userId = result.Data });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(AdminLoginCommand command)
    {
        var result = await Mediator.Send(command);
        if (!result.Succeeded) return Unauthorized(new { errors = result.Errors });
        return Ok(result.Data);
    }
}
