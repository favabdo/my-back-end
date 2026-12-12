using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Application.Common.Models;
using NileTechno.Application.Features.Catalog.DTOs;
using NileTechno.Infrastructure.Configuration;

namespace NileTechno.Infrastructure.Services;

/// <summary>
/// شاشة الأدمن لإظهار وإخفاء المنتجات والأقسام.
/// بتقرأ وبتكتب عمود Status في EC_Products / EC_Groups مباشرةً،
/// ونفس منطق المزامنة مع الـ ERP بيسيبه زي ما هو (الاستوك أكبر من صفر).
/// </summary>
public class EcCatalogAdminQuery : ICatalogAdminQuery
{
    private const string ProductSelect = """
        SELECT
            p.Code AS itemcode,
            p.Name AS itemname,
            ISNULL(g.Code, '') AS groupid,
            ISNULL(g.Name, '') AS groupname,
            CONVERT(decimal(18,2), p.Price) AS price,
            CONVERT(decimal(18,2), p.Stock) AS stock,
            ISNULL(p.ProductImg, '') AS image,
            p.Status AS status
        FROM dbo.EC_Products AS p
        LEFT JOIN dbo.EC_Groups AS g ON g.Id = p.GroupID
        WHERE (@groupId IS NULL OR g.Code = @groupId)
          AND (@search IS NULL OR p.Name LIKE @search OR p.Code LIKE @search)
        """;

    private readonly string _connectionString;

    public EcCatalogAdminQuery(IConfiguration configuration)
    {
        _connectionString = SqlConnectionString.Resolve(configuration);
    }

    public async Task<PaginatedList<AdminCatalogProductDto>> GetProductsAsync(
        string? search,
        string? groupId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var page = pageNumber < 1 ? 1 : pageNumber;
        var take = Math.Min(Math.Max(pageSize <= 0 ? 50 : pageSize, 1), 200);

        const string countSql = """
            SELECT COUNT(*)
            FROM dbo.EC_Products AS p
            LEFT JOIN dbo.EC_Groups AS g ON g.Id = p.GroupID
            WHERE (@groupId IS NULL OR g.Code = @groupId)
              AND (@search IS NULL OR p.Name LIKE @search OR p.Code LIKE @search)
            """;

        var dataSql = ProductSelect + " ORDER BY p.Name OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var countCommand = connection.CreateCommand();
        countCommand.CommandText = countSql;
        countCommand.CommandTimeout = 60;
        AddFilters(countCommand, groupId, search);
        var total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));

        await using var dataCommand = connection.CreateCommand();
        dataCommand.CommandText = dataSql;
        dataCommand.CommandTimeout = 60;
        AddFilters(dataCommand, groupId, search);
        dataCommand.Parameters.Add(new SqlParameter("@skip", SqlDbType.Int) { Value = (page - 1) * take });
        dataCommand.Parameters.Add(new SqlParameter("@take", SqlDbType.Int) { Value = take });

        var items = new List<AdminCatalogProductDto>();
        await using var reader = await dataCommand.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new AdminCatalogProductDto
            {
                ItemCode = ItemStockQuery.ReadString(reader, "itemcode"),
                ItemName = ItemStockQuery.ReadString(reader, "itemname"),
                GroupId = ItemStockQuery.ReadString(reader, "groupid"),
                GroupName = ItemStockQuery.ReadString(reader, "groupname"),
                Price = ItemStockQuery.ReadDecimal(reader, "price"),
                Stock = ItemStockQuery.ReadDecimal(reader, "stock"),
                Image = ItemStockQuery.ReadString(reader, "image"),
                Status = (int)ItemStockQuery.ReadDecimal(reader, "status")
            });
        }

        return new PaginatedList<AdminCatalogProductDto>(items, total, page, take);
    }

    public async Task<IReadOnlyList<AdminCatalogGroupDto>> GetGroupsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                g.Code AS groupid,
                g.Name AS groupname,
                g.Status AS status,
                COUNT(p.Code) AS itemcount,
                SUM(CASE WHEN p.Status = 1 THEN 1 ELSE 0 END) AS visiblecount
            FROM dbo.EC_Groups AS g
            LEFT JOIN dbo.EC_Products AS p ON p.GroupID = g.Id
            GROUP BY g.Code, g.Name, g.Status
            ORDER BY g.Name
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 60;

        var groups = new List<AdminCatalogGroupDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            groups.Add(new AdminCatalogGroupDto
            {
                GroupId = ItemStockQuery.ReadString(reader, "groupid"),
                GroupName = ItemStockQuery.ReadString(reader, "groupname"),
                Status = (int)ItemStockQuery.ReadDecimal(reader, "status"),
                ItemCount = (int)ItemStockQuery.ReadDecimal(reader, "itemcount"),
                VisibleItemCount = (int)ItemStockQuery.ReadDecimal(reader, "visiblecount")
            });
        }

        return groups;
    }

    public async Task<bool?> SetProductStatusAsync(string code, bool visible, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        const string sql = """
            UPDATE dbo.EC_Products
            SET Status = @status,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Code = @code
            """;

        var affected = await ExecuteStatusUpdateAsync(sql, code.Trim(), visible, cancellationToken);
        return affected > 0 ? visible : null;
    }

    public async Task<bool?> SetGroupStatusAsync(string code, bool visible, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        const string sql = """
            UPDATE dbo.EC_Groups
            SET Status = @status,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Code = @code
            """;

        var affected = await ExecuteStatusUpdateAsync(sql, code.Trim(), visible, cancellationToken);
        return affected > 0 ? visible : null;
    }

    private async Task<int> ExecuteStatusUpdateAsync(string sql, string code, bool visible, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@status", SqlDbType.Int) { Value = visible ? 1 : 0 });
        command.Parameters.Add(new SqlParameter("@code", SqlDbType.NVarChar, 50) { Value = code });
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddFilters(SqlCommand command, string? groupId, string? search)
    {
        command.Parameters.Add(new SqlParameter("@groupId", SqlDbType.NVarChar, 100)
        {
            Value = string.IsNullOrWhiteSpace(groupId) ? DBNull.Value : groupId.Trim()
        });
        command.Parameters.Add(new SqlParameter("@search", SqlDbType.NVarChar, 200)
        {
            Value = string.IsNullOrWhiteSpace(search) ? DBNull.Value : $"%{search.Trim()}%"
        });
    }
}
