using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NileTechno.Application.Common.Interfaces;

namespace NileTechno.API.Controllers;

/// <summary>
/// إظهار وإخفاء المنتجات والأقسام من لوحة التحكم (عمود Status في EC_Products / EC_Groups).
/// </summary>
[Authorize(Roles = "Admin,MainAdmin")]
[Route("api/admin/catalog")]
public class AdminCatalogController : ApiControllerBase
{
    private readonly ICatalogAdminQuery _catalog;

    public AdminCatalogController(ICatalogAdminQuery catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? search,
        [FromQuery] string? groupId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
        => Ok(await _catalog.GetProductsAsync(search, groupId, page, pageSize, ct));

    [HttpGet("groups")]
    public async Task<IActionResult> GetGroups(CancellationToken ct)
        => Ok(await _catalog.GetGroupsAsync(ct));

    [HttpPost("products/{code}/status")]
    public async Task<IActionResult> SetProductStatus(string code, [FromBody] SetCatalogStatusRequest body, CancellationToken ct)
    {
        if (body?.Status is null)
            return BadRequest(new { error = "حقل status مطلوب: 1 ظاهر، 0 مخفي" });

        var result = await _catalog.SetProductStatusAsync(code, body.Status.Value != 0, ct);
        if (result is null)
            return NotFound(new { error = "الصنف غير موجود" });

        return Ok(new { success = true, code, status = result.Value ? 1 : 0 });
    }

    [HttpPost("groups/{code}/status")]
    public async Task<IActionResult> SetGroupStatus(string code, [FromBody] SetCatalogStatusRequest body, CancellationToken ct)
    {
        if (body?.Status is null)
            return BadRequest(new { error = "حقل status مطلوب: 1 ظاهر، 0 مخفي" });

        var result = await _catalog.SetGroupStatusAsync(code, body.Status.Value != 0, ct);
        if (result is null)
            return NotFound(new { error = "القسم غير موجود" });

        return Ok(new { success = true, code, status = result.Value ? 1 : 0 });
    }
}

public class SetCatalogStatusRequest
{
    public int? Status { get; set; }
}
