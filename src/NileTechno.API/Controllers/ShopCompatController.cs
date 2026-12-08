using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Domain.Entities;

namespace NileTechno.API.Controllers;

[Route("api")]
public class ShopCompatController : ApiControllerBase
{
    private readonly IApplicationDbContext _db;

    public ShopCompatController(IApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("payment-methods")]
    public IActionResult PaymentMethods() => Ok(new[]
    {
        new
        {
            id = "cod",
            name = "الدفع عند الاستلام كاش",
            description = "ادفع نقداً عند استلام طلبك من مندوب التوصيل بعد فحصه بالكامل."
        }
    });

    [HttpGet("shipping-methods")]
    public async Task<IActionResult> ShippingMethods(CancellationToken ct)
    {
        var zones = await _db.ShippingZones.AsNoTracking()
            .Where(z => z.Active)
            .OrderBy(z => z.Name)
            .ToListAsync(ct);

        if (zones.Count == 0)
            return Ok(Array.Empty<object>());

        return Ok(zones.Select(z => new
        {
            id = z.Code,
            name = z.Name,
            price = z.Price,
            description = $"التوصيل إلى {z.Name}"
        }));
    }

    /// <summary>منتجات السلايدر اللي الأدمن اختارها — عام للزوار عشان تظهر في البانر.</summary>
    [HttpGet("featured-products")]
    public async Task<IActionResult> GetFeaturedProducts(CancellationToken ct)
    {
        var settings = await _db.StoreSettingsList.AsNoTracking().FirstOrDefaultAsync(ct);
        return Ok(ReadFeaturedIds(settings?.ExtraJson));
    }

    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpPut("featured-products")]
    public async Task<IActionResult> SaveFeaturedProducts([FromBody] FeaturedProductsRequest body, CancellationToken ct)
    {
        var ids = (body.Ids ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct()
            .ToList();

        var settings = await _db.StoreSettingsList.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new StoreSettings();
            _db.StoreSettingsList.Add(settings);
        }

        // بنحفظ الأرقام جوه ExtraJson مع الاحتفاظ بأي إعدادات تانية موجودة
        JsonObject root;
        try
        {
            root = string.IsNullOrWhiteSpace(settings.ExtraJson)
                ? new JsonObject()
                : JsonNode.Parse(settings.ExtraJson) as JsonObject ?? new JsonObject();
        }
        catch
        {
            root = new JsonObject();
        }

        var array = new JsonArray();
        foreach (var id in ids) array.Add(id);
        root["featuredProductIds"] = array;

        settings.ExtraJson = root.ToJsonString();
        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new { success = true, ids });
    }

    private static List<string> ReadFeaturedIds(string? extraJson)
    {
        if (string.IsNullOrWhiteSpace(extraJson)) return new List<string>();
        try
        {
            var root = JsonNode.Parse(extraJson) as JsonObject;
            if (root?["featuredProductIds"] is not JsonArray array) return new List<string>();
            return array
                .Select(node => node?.ToString() ?? "")
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToList();
        }
        catch
        {
            return new List<string>();
        }
    }

    [HttpGet("admin/config")]
    public async Task<IActionResult> AdminConfig(CancellationToken ct)
    {
        var settings = await _db.StoreSettingsList.AsNoTracking().FirstOrDefaultAsync(ct);
        return Ok(new
        {
            storeName = settings?.StoreName ?? "المتجر الإلكتروني",
            storeTitle = settings?.StoreTitle ?? "متجرك الإلكتروني",
            promoTagline = settings?.PromoTagline ?? "",
            logoUrl = settings?.LogoUrl ?? "",
            primaryColor = settings?.PrimaryColor ?? "",
            freeShippingMin = settings?.FreeShippingMin ?? 0,
            announcementText = settings?.AnnouncementText ?? "",
            announcementEnabled = settings?.AnnouncementEnabled ?? false,
            extraJson = settings?.ExtraJson
        });
    }

    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpPut("admin/config")]
    public async Task<IActionResult> SaveAdminConfig([FromBody] StoreSettingsRequest body, CancellationToken ct)
    {
        var settings = await _db.StoreSettingsList.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new StoreSettings();
            _db.StoreSettingsList.Add(settings);
        }

        if (body.StoreName is not null) settings.StoreName = body.StoreName;
        if (body.StoreTitle is not null) settings.StoreTitle = body.StoreTitle;
        if (body.PromoTagline is not null) settings.PromoTagline = body.PromoTagline;
        if (body.LogoUrl is not null) settings.LogoUrl = body.LogoUrl;
        if (body.PrimaryColor is not null) settings.PrimaryColor = body.PrimaryColor;
        if (body.FreeShippingMin is not null) settings.FreeShippingMin = body.FreeShippingMin.Value;
        if (body.AnnouncementText is not null) settings.AnnouncementText = body.AnnouncementText;
        if (body.AnnouncementEnabled is not null) settings.AnnouncementEnabled = body.AnnouncementEnabled.Value;
        if (body.ExtraJson is not null) settings.ExtraJson = body.ExtraJson;
        settings.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(new { success = true });
    }
}

public class FeaturedProductsRequest
{
    public List<string>? Ids { get; set; }
}

public class StoreSettingsRequest
{
    public string? StoreName { get; set; }
    public string? StoreTitle { get; set; }
    public string? PromoTagline { get; set; }
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public decimal? FreeShippingMin { get; set; }
    public string? AnnouncementText { get; set; }
    public bool? AnnouncementEnabled { get; set; }
    public string? ExtraJson { get; set; }
}
