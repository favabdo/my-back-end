using NileTechno.Application.Common.Models;
using NileTechno.Application.Features.Catalog.DTOs;

namespace NileTechno.Application.Common.Interfaces;

/// <summary>
/// قراءة كل المنتجات والأقسام (ظاهرة ومخفية) من EC_Products / EC_Groups،
/// وتغيير عمود Status من لوحة التحكم.
/// </summary>
public interface ICatalogAdminQuery
{
    Task<PaginatedList<AdminCatalogProductDto>> GetProductsAsync(
        string? search,
        string? groupId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminCatalogGroupDto>> GetGroupsAsync(CancellationToken cancellationToken = default);

    /// <summary>يرجع true/false للحالة الجديدة، أو null لو الصنف مش موجود.</summary>
    Task<bool?> SetProductStatusAsync(string code, bool visible, CancellationToken cancellationToken = default);

    /// <summary>يرجع true/false للحالة الجديدة، أو null لو القسم مش موجود.</summary>
    Task<bool?> SetGroupStatusAsync(string code, bool visible, CancellationToken cancellationToken = default);
}
