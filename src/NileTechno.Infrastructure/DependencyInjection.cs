using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Infrastructure.Configuration;
using NileTechno.Infrastructure.Identity;
using NileTechno.Infrastructure.Persistence;
using NileTechno.Infrastructure.Services;

namespace NileTechno.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = SqlConnectionString.Resolve(configuration);

        services.AddDataProtection()
            .SetApplicationName("NileTechno.API")
            .UseEphemeralDataProtectionProvider();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddHttpContextAccessor();

        services.AddHttpClient(nameof(GoogleTokenValidator));

        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<IDateTime, DateTimeService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ILoginAccountStore, LoginAccountStore>();
        services.AddScoped<IAdminAccountStore, AdminAccountStore>();
        services.AddScoped<ILoginSecretHasher, LoginSecretHasher>();
        services.AddSingleton<IAdminRoleProvider, AdminRoleProvider>();
        services.AddScoped<IAuthSessionService, AuthSessionService>();
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<ISqlSchemaBootstrapper, SqlSchemaBootstrapper>();

        services.AddScoped<IEmailService, EmailService>();

        // ItemStockQuery = live ERP source (admin stock + catalog sync input).
        // EcProductCatalogQuery = storefront reads from EC_Products.
        services.AddScoped<ItemStockQuery>();
        services.AddScoped<EcProductCatalogQuery>();
        services.AddScoped<IItemStockQuery>(sp => sp.GetRequiredService<EcProductCatalogQuery>());
        services.AddScoped<ICatalogAdminQuery, EcCatalogAdminQuery>();

        services.AddScoped<IErpSalesPostingService, ErpSalesPostingService>();
        services.AddScoped<CartStore>();

        services.AddHostedService<ProductCatalogSyncService>();
        services.AddHostedService<ErpPostingRetryService>();

        return services;
    }
}
