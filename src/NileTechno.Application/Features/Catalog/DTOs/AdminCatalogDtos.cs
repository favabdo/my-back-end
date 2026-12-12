namespace NileTechno.Application.Features.Catalog.DTOs;

/// <summary>صف في شاشة إظهار وإخفاء المنتجات — Status: 1 ظاهر، 0 مخفي.</summary>
public class AdminCatalogProductDto
{
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string GroupId { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Stock { get; set; }
    public string Image { get; set; } = string.Empty;
    public int Status { get; set; }
}

/// <summary>قسم (جروب) مع عدد المنتجات الظاهرة والمخفية.</summary>
public class AdminCatalogGroupDto
{
    public string GroupId { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public int Status { get; set; }
    public int ItemCount { get; set; }
    public int VisibleItemCount { get; set; }
}
