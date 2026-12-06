using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Infrastructure.Configuration;

namespace NileTechno.Infrastructure.Persistence;

public class SqlSchemaBootstrapper : ISqlSchemaBootstrapper
{
    private readonly string _connectionString;
    private readonly ILogger<SqlSchemaBootstrapper> _logger;

    public SqlSchemaBootstrapper(ILogger<SqlSchemaBootstrapper> logger)
    {
        _connectionString = SqlConnectionString.Resolve();
        _logger = logger;
    }

    public async Task EnsureAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await EnsureIdentityAsync(connection, cancellationToken);
        await EnsureLoginAccountsAsync(connection, cancellationToken);
        await EnsureAdminAccountsAsync(connection, cancellationToken);
        await EnsureBusinessTablesAsync(connection, cancellationToken);
    }

    private async Task EnsureIdentityAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        // ترقية الجداول القديمة (AspNet*) لاصطلاح تسمية Ec_... مع الحفاظ على البيانات
        await RenameTableIfNeededAsync(connection, "AspNetUsers", "Ec_AspNetUsers", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetRoles", "Ec_AspNetRoles", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetUserRoles", "Ec_AspNetUserRoles", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetUserClaims", "Ec_AspNetUserClaims", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetUserLogins", "Ec_AspNetUserLogins", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetUserTokens", "Ec_AspNetUserTokens", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AspNetRoleClaims", "Ec_AspNetRoleClaims", cancellationToken);

        if (!await TableExistsAsync(connection, "Ec_AspNetUsers", cancellationToken))
        {
            _logger.LogInformation("Creating table dbo.Ec_AspNetUsers");
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetUsers (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_AspNetUsers PRIMARY KEY,
                    UserName nvarchar(256) NULL,
                    NormalizedUserName nvarchar(256) NULL,
                    Email nvarchar(256) NULL,
                    NormalizedEmail nvarchar(256) NULL,
                    EmailConfirmed bit NOT NULL CONSTRAINT DF_AspNetUsers_EmailConfirmed DEFAULT (0),
                    PasswordHash nvarchar(max) NULL,
                    SecurityStamp nvarchar(max) NULL,
                    ConcurrencyStamp nvarchar(max) NULL,
                    PhoneNumber nvarchar(max) NULL,
                    PhoneNumberConfirmed bit NOT NULL CONSTRAINT DF_AspNetUsers_PhoneNumberConfirmed DEFAULT (0),
                    TwoFactorEnabled bit NOT NULL CONSTRAINT DF_AspNetUsers_TwoFactorEnabled DEFAULT (0),
                    LockoutEnd datetimeoffset NULL,
                    LockoutEnabled bit NOT NULL CONSTRAINT DF_AspNetUsers_LockoutEnabled DEFAULT (1),
                    AccessFailedCount int NOT NULL CONSTRAINT DF_AspNetUsers_AccessFailedCount DEFAULT (0),
                    FullName nvarchar(200) NOT NULL CONSTRAINT DF_AspNetUsers_FullName DEFAULT (''),
                    Role int NOT NULL CONSTRAINT DF_AspNetUsers_Role DEFAULT (0),
                    IsBlocked bit NOT NULL CONSTRAINT DF_AspNetUsers_IsBlocked DEFAULT (0),
                    BlockedAt datetime2 NULL,
                    LoyaltyPoints int NOT NULL CONSTRAINT DF_AspNetUsers_LoyaltyPoints DEFAULT (100),
                    LastLoginAt datetime2 NULL,
                    RefreshToken nvarchar(max) NULL,
                    RefreshTokenExpiresAtUtc datetime2 NULL
                );
                CREATE UNIQUE INDEX UserNameIndex ON dbo.Ec_AspNetUsers (NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
                CREATE INDEX EmailIndex ON dbo.Ec_AspNetUsers (NormalizedEmail);
                """, cancellationToken);
        }
        else
        {
            _logger.LogInformation("Table dbo.Ec_AspNetUsers already exists; checking missing columns only");
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "UserName", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "NormalizedUserName", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "Email", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "NormalizedEmail", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "EmailConfirmed", "bit NOT NULL CONSTRAINT DF_AspNetUsers_EmailConfirmed DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "PasswordHash", "nvarchar(max) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "SecurityStamp", "nvarchar(max) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "ConcurrencyStamp", "nvarchar(max) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "PhoneNumber", "nvarchar(max) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "PhoneNumberConfirmed", "bit NOT NULL CONSTRAINT DF_AspNetUsers_PhoneNumberConfirmed DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "TwoFactorEnabled", "bit NOT NULL CONSTRAINT DF_AspNetUsers_TwoFactorEnabled DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "LockoutEnd", "datetimeoffset NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "LockoutEnabled", "bit NOT NULL CONSTRAINT DF_AspNetUsers_LockoutEnabled DEFAULT (1)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "AccessFailedCount", "int NOT NULL CONSTRAINT DF_AspNetUsers_AccessFailedCount DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "FullName", "nvarchar(200) NOT NULL CONSTRAINT DF_AspNetUsers_FullName DEFAULT ('')", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "Role", "int NOT NULL CONSTRAINT DF_AspNetUsers_Role DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "IsBlocked", "bit NOT NULL CONSTRAINT DF_AspNetUsers_IsBlocked DEFAULT (0)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "BlockedAt", "datetime2 NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "LoyaltyPoints", "int NOT NULL CONSTRAINT DF_AspNetUsers_LoyaltyPoints DEFAULT (100)", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "LastLoginAt", "datetime2 NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "RefreshToken", "nvarchar(max) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetUsers", "RefreshTokenExpiresAtUtc", "datetime2 NULL", cancellationToken);

            if (await TableExistsAsync(connection, "AspNetUsers", cancellationToken))
            {
                await ExecuteAsync(connection, """
                    UPDATE dbo.AspNetUsers
                    SET NormalizedEmail = UPPER(Email)
                    WHERE NormalizedEmail IS NULL AND Email IS NOT NULL;
                    UPDATE dbo.AspNetUsers
                    SET NormalizedUserName = UPPER(UserName)
                    WHERE NormalizedUserName IS NULL AND UserName IS NOT NULL;
                    """, cancellationToken);
            }
            else
            {
                _logger.LogInformation("dbo.AspNetUsers table does not exist; skipping data migration update");
            }
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetRoles", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetRoles (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_AspNetRoles PRIMARY KEY,
                    Name nvarchar(256) NULL,
                    NormalizedName nvarchar(256) NULL,
                    ConcurrencyStamp nvarchar(max) NULL
                );
                CREATE UNIQUE INDEX RoleNameIndex ON dbo.Ec_AspNetRoles (NormalizedName) WHERE NormalizedName IS NOT NULL;
                """, cancellationToken);
        }
        else
        {
            await EnsureColumnAsync(connection, "Ec_AspNetRoles", "Name", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetRoles", "NormalizedName", "nvarchar(256) NULL", cancellationToken);
            await EnsureColumnAsync(connection, "Ec_AspNetRoles", "ConcurrencyStamp", "nvarchar(max) NULL", cancellationToken);
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetUserRoles", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetUserRoles (
                    UserId uniqueidentifier NOT NULL,
                    RoleId uniqueidentifier NOT NULL,
                    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY (UserId, RoleId)
                );
                """, cancellationToken);
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetUserClaims", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetUserClaims (
                    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AspNetUserClaims PRIMARY KEY,
                    UserId uniqueidentifier NOT NULL,
                    ClaimType nvarchar(max) NULL,
                    ClaimValue nvarchar(max) NULL
                );
                """, cancellationToken);
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetUserLogins", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetUserLogins (
                    LoginProvider nvarchar(450) NOT NULL,
                    ProviderKey nvarchar(450) NOT NULL,
                    ProviderDisplayName nvarchar(max) NULL,
                    UserId uniqueidentifier NOT NULL,
                    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY (LoginProvider, ProviderKey)
                );
                """, cancellationToken);
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetUserTokens", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetUserTokens (
                    UserId uniqueidentifier NOT NULL,
                    LoginProvider nvarchar(450) NOT NULL,
                    Name nvarchar(450) NOT NULL,
                    Value nvarchar(max) NULL,
                    CONSTRAINT PK_AspNetUserTokens PRIMARY KEY (UserId, LoginProvider, Name)
                );
                """, cancellationToken);
        }

        if (!await TableExistsAsync(connection, "Ec_AspNetRoleClaims", cancellationToken))
        {
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_AspNetRoleClaims (
                    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AspNetRoleClaims PRIMARY KEY,
                    RoleId uniqueidentifier NOT NULL,
                    ClaimType nvarchar(max) NULL,
                    ClaimValue nvarchar(max) NULL
                );
                """, cancellationToken);
        }
    }

    private async Task EnsureLoginAccountsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string table = "Ec_LoginAccounts";
        await RenameTableIfNeededAsync(connection, "LoginAccounts", table, cancellationToken);

        if (await TableExistsAsync(connection, table, cancellationToken)
            && !await HasIntIdentityIdAsync(connection, table, cancellationToken)
            && await TableRowCountAsync(connection, table, cancellationToken) == 0)
        {
            _logger.LogInformation("Recreating empty dbo.{Table} with IDENTITY(1,1) Id", table);
            await ExecuteAsync(connection, "DROP TABLE dbo.Ec_LoginAccounts;", cancellationToken);
        }

        if (!await TableExistsAsync(connection, table, cancellationToken))
        {
            _logger.LogInformation("Creating table dbo.{Table}", table);
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_LoginAccounts (
                    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ec_LoginAccounts PRIMARY KEY,
                    Email nvarchar(256) NOT NULL,
                    NormalizedEmail nvarchar(256) NOT NULL,
                    PasswordHash nvarchar(max) NOT NULL,
                    AuthProvider nvarchar(32) NOT NULL,
                    GoogleSubject nvarchar(128) NULL,
                    GoogleSignInToken nvarchar(max) NULL,
                    FullName nvarchar(200) NOT NULL,
                    EmailConfirmed bit NOT NULL CONSTRAINT DF_Ec_LoginAccounts_EmailConfirmed DEFAULT (0),
                    IsBlocked bit NOT NULL CONSTRAINT DF_Ec_LoginAccounts_IsBlocked DEFAULT (0),
                    BlockedAt datetime2 NULL,
                    LoyaltyPoints int NOT NULL CONSTRAINT DF_Ec_LoginAccounts_LoyaltyPoints DEFAULT (100),
                    Phone nvarchar(32) NULL,
                    RefreshToken nvarchar(max) NULL,
                    RefreshTokenExpiresAtUtc datetime2 NULL,
                    LastLoginAt datetime2 NULL,
                    CreatedAt datetime2 NOT NULL CONSTRAINT DF_Ec_LoginAccounts_CreatedAt DEFAULT (SYSUTCDATETIME()),
                    UpdatedAt datetime2 NULL
                );
                CREATE UNIQUE INDEX IX_Ec_LoginAccounts_NormalizedEmail
                    ON dbo.Ec_LoginAccounts (NormalizedEmail);
                CREATE UNIQUE INDEX IX_Ec_LoginAccounts_GoogleSubject
                    ON dbo.Ec_LoginAccounts (GoogleSubject)
                    WHERE GoogleSubject IS NOT NULL;
                """, cancellationToken);
            return;
        }

        _logger.LogInformation("Table dbo.{Table} already exists; checking missing columns only", table);

        await EnsureColumnAsync(connection, table, "Email", "nvarchar(256) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "NormalizedEmail", "nvarchar(256) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "PasswordHash", "nvarchar(max) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "AuthProvider", "nvarchar(32) NOT NULL CONSTRAINT DF_Ec_LoginAccounts_AuthProvider DEFAULT ('Password')", cancellationToken);
        await EnsureColumnAsync(connection, table, "GoogleSubject", "nvarchar(128) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "GoogleSignInToken", "nvarchar(max) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "FullName", "nvarchar(200) NOT NULL CONSTRAINT DF_Ec_LoginAccounts_FullName DEFAULT ('')", cancellationToken);
        await EnsureColumnAsync(connection, table, "EmailConfirmed", "bit NOT NULL CONSTRAINT DF_Ec_LoginAccounts_EmailConfirmed DEFAULT (0)", cancellationToken);
        await EnsureColumnAsync(connection, table, "IsBlocked", "bit NOT NULL CONSTRAINT DF_Ec_LoginAccounts_IsBlocked DEFAULT (0)", cancellationToken);
        await EnsureColumnAsync(connection, table, "BlockedAt", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "LoyaltyPoints", "int NOT NULL CONSTRAINT DF_Ec_LoginAccounts_LoyaltyPoints DEFAULT (100)", cancellationToken);
        await EnsureColumnAsync(connection, table, "Phone", "nvarchar(32) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "RefreshToken", "nvarchar(max) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "RefreshTokenExpiresAtUtc", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "LastLoginAt", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "CreatedAt", "datetime2 NOT NULL CONSTRAINT DF_Ec_LoginAccounts_CreatedAt DEFAULT (SYSUTCDATETIME())", cancellationToken);
        await EnsureColumnAsync(connection, table, "UpdatedAt", "datetime2 NULL", cancellationToken);

        await EnsureIndexAsync(connection, table, "IX_Ec_LoginAccounts_NormalizedEmail", """
            CREATE UNIQUE INDEX IX_Ec_LoginAccounts_NormalizedEmail
                ON dbo.Ec_LoginAccounts (NormalizedEmail);
            """, cancellationToken);

        await EnsureIndexAsync(connection, table, "IX_Ec_LoginAccounts_GoogleSubject", """
            CREATE UNIQUE INDEX IX_Ec_LoginAccounts_GoogleSubject
                ON dbo.Ec_LoginAccounts (GoogleSubject)
                WHERE GoogleSubject IS NOT NULL;
            """, cancellationToken);
    }

    private async Task RenameTableIfNeededAsync(
        SqlConnection connection,
        string oldName,
        string newName,
        CancellationToken cancellationToken)
    {
        if (await TableExistsAsync(connection, newName, cancellationToken))
            return;
        if (!await TableExistsAsync(connection, oldName, cancellationToken))
            return;

        _logger.LogInformation("Renaming dbo.{Old} to dbo.{New}", oldName, newName);
        await ExecuteAsync(connection, $"EXEC sp_rename N'dbo.{oldName}', N'{newName}';", cancellationToken);
    }

    private static async Task<bool> HasIntIdentityIdAsync(
        SqlConnection connection,
        string table,
        CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT 1
            FROM sys.columns c
            INNER JOIN sys.tables t ON c.object_id = t.object_id
            INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
            WHERE t.name = @table
              AND SCHEMA_NAME(t.schema_id) = N'dbo'
              AND c.name = N'Id'
              AND ty.name = N'int'
              AND c.is_identity = 1;
            """;
        cmd.Parameters.AddWithValue("@table", table);
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }

    private static async Task<int> TableRowCountAsync(
        SqlConnection connection,
        string table,
        CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT COUNT_BIG(*) FROM dbo.{table};";
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    private static async Task<bool> TableExistsAsync(SqlConnection connection, string table, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT 1
            FROM sys.tables
            WHERE name = @table AND schema_id = SCHEMA_ID(N'dbo');
            """;
        cmd.Parameters.AddWithValue("@table", table);
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }

    private async Task EnsureColumnAsync(
        SqlConnection connection,
        string table,
        string column,
        string sqlType,
        CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT 1
            FROM sys.columns c
            INNER JOIN sys.tables t ON c.object_id = t.object_id
            WHERE t.name = @table
              AND SCHEMA_NAME(t.schema_id) = N'dbo'
              AND c.name = @column;
            """;
        check.Parameters.AddWithValue("@table", table);
        check.Parameters.AddWithValue("@column", column);
        var exists = await check.ExecuteScalarAsync(cancellationToken);
        if (exists is not null)
            return;

        _logger.LogInformation("Adding column {Column} to dbo.{Table}", column, table);
        await ExecuteAsync(connection, $"ALTER TABLE dbo.{table} ADD {column} {sqlType};", cancellationToken);
    }

    private async Task WidenColumnAsync(SqlConnection connection, string table, string column, string newTypeSql, int minLength, CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            DECLARE @len int = -1;
            SELECT @len = CASE WHEN c.max_length = -1 THEN 4000 ELSE c.max_length / 2 END
            FROM sys.columns c
            INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.' + @table) AND c.name = @col AND ty.name = N'nvarchar';
            SELECT @len;
            """;
        check.Parameters.AddWithValue("@table", table);
        check.Parameters.AddWithValue("@col", column);
        var raw = await check.ExecuteScalarAsync(cancellationToken);
        var current = (raw is null or DBNull) ? -1 : Convert.ToInt32(raw);
        if (current >= 0 && current < minLength)
        {
            _logger.LogInformation("Widening dbo.{Table}.{Column} to {Type}", table, column, newTypeSql);
            await ExecuteAsync(connection, $"ALTER TABLE dbo.{table} ALTER COLUMN {column} {newTypeSql};", cancellationToken);
        }
    }

    private async Task DropEmptyTableIfShapeChangedAsync(
        SqlConnection connection,
        string table,
        string sentinelColumn,
        string? wrongColumnType,
        CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            DECLARE @shape int = 0;
            IF OBJECT_ID(N'dbo.' + @table) IS NOT NULL
            BEGIN
                IF @wrongType IS NULL
                    SET @shape = CASE WHEN COL_LENGTH(N'dbo.' + @table, @col) IS NULL THEN 1 ELSE 0 END;
                ELSE
                    SET @shape = CASE WHEN EXISTS (
                            SELECT 1 FROM sys.columns c
                            INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
                            WHERE c.object_id = OBJECT_ID(N'dbo.' + @table)
                              AND c.name = @col AND ty.name = @wrongType) THEN 1 ELSE 0 END;
            END
            SELECT @shape;
            """;
        check.Parameters.AddWithValue("@table", table);
        check.Parameters.AddWithValue("@col", sentinelColumn);
        check.Parameters.AddWithValue("@wrongType", (object?)wrongColumnType ?? DBNull.Value);
        var needsWork = Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken)) == 1;
        if (!needsWork)
            return;

        await using var count = connection.CreateCommand();
        count.CommandText = $"SELECT COUNT(*) FROM dbo.{table};";
        var rows = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken));
        if (rows > 0)
        {
            _logger.LogWarning("dbo.{Table} has the legacy shape but holds {Rows} rows; leaving it untouched", table, rows);
            return;
        }

        _logger.LogInformation("Dropping empty legacy-shaped table dbo.{Table} for recreation", table);

        await using var fkDrop = connection.CreateCommand();
        fkDrop.CommandText = """
            DECLARE @sql nvarchar(max) = N'';
            SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) + N'.'
                        + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) + N' DROP CONSTRAINT '
                        + QUOTENAME(fk.name) + N';'
            FROM sys.foreign_keys fk
            WHERE fk.referenced_object_id = OBJECT_ID(N'dbo.' + @table);
            IF @sql <> N'' EXEC sp_executesql @sql;
            """;
        fkDrop.Parameters.AddWithValue("@table", table);
        await fkDrop.ExecuteNonQueryAsync(cancellationToken);

        await ExecuteAsync(connection, $"DROP TABLE dbo.{table};", cancellationToken);
    }

    private const string UserAddressTableDdl = """
        CREATE TABLE dbo.Ec_UserAddresses (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserAddresses PRIMARY KEY,
            UserId nvarchar(64) NOT NULL,
            Label nvarchar(100) NOT NULL,
            Governorate nvarchar(100) NOT NULL,
            Details nvarchar(500) NULL,
            Latitude float NULL,
            Longitude float NULL,
            IsDefault bit NOT NULL CONSTRAINT DF_UserAddresses_IsDefault DEFAULT (0),
            CreatedAt datetime2 NOT NULL CONSTRAINT DF_UserAddresses_CreatedAt DEFAULT (SYSUTCDATETIME()),
            UpdatedAt datetime2 NULL
        );
        CREATE INDEX IX_UserAddresses_UserId ON dbo.Ec_UserAddresses (UserId);
        """;

    private async Task ConvertUserAddressIdToIntIdentityAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string table = "Ec_UserAddresses";
        const string staging = "Ec_UserAddresses_GuidId_Staging";

        if (!await TableExistsAsync(connection, table, cancellationToken)) return;
        if (await HasIntIdentityIdAsync(connection, table, cancellationToken)) return;

        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT 1
            FROM sys.columns c
            INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.' + @table)
              AND c.name = N'Id' AND ty.name = N'uniqueidentifier';
            """;
        check.Parameters.AddWithValue("@table", table);
        if (await check.ExecuteScalarAsync(cancellationToken) is null) return;

        var rows = await TableRowCountAsync(connection, table, cancellationToken);
        _logger.LogInformation(
            "Converting dbo.{Table}.Id from uniqueidentifier to int IDENTITY(1,1); {Rows} rows copied through dbo.{Staging}",
            table, rows, staging);

        await ExecuteAsync(connection, $"""
            IF OBJECT_ID(N'dbo.{staging}') IS NOT NULL DROP TABLE dbo.{staging};
            SELECT * INTO dbo.{staging} FROM dbo.{table};
            DROP TABLE dbo.{table};
            """, cancellationToken);

        await ExecuteAsync(connection, UserAddressTableDdl, cancellationToken);

        await ExecuteAsync(connection, $"""
            INSERT INTO dbo.{table} (UserId, Label, Governorate, Details, Latitude, Longitude, IsDefault, CreatedAt, UpdatedAt)
            SELECT UserId, Label, Governorate, Details, Latitude, Longitude, IsDefault, CreatedAt, UpdatedAt
            FROM dbo.{staging}
            ORDER BY CreatedAt;
            DROP TABLE dbo.{staging};
            """, cancellationToken);
    }

    private static async Task EnsureIndexAsync(
        SqlConnection connection,
        string table,
        string indexName,
        string createSql,
        CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT 1
            FROM sys.indexes
            WHERE name = @index AND object_id = OBJECT_ID(@table);
            """;
        check.Parameters.AddWithValue("@index", indexName);
        check.Parameters.AddWithValue("@table", $"dbo.{table}");
        var result = await check.ExecuteScalarAsync(cancellationToken);
        if (result is not null)
            return;

        await ExecuteAsync(connection, createSql, cancellationToken);
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Separate admin accounts table. It has exactly the same columns as Ec_LoginAccounts
    /// so one e-mail can hold a normal customer account and an admin account at once.
    /// </summary>
    private async Task EnsureAdminAccountsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string table = "Ec_Admin";

        if (!await TableExistsAsync(connection, table, cancellationToken))
        {
            _logger.LogInformation("Creating table dbo.{Table}", table);
            await ExecuteAsync(connection, """
                CREATE TABLE dbo.Ec_Admin (
                    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ec_Admin PRIMARY KEY,
                    Email nvarchar(256) NOT NULL,
                    NormalizedEmail nvarchar(256) NOT NULL,
                    PasswordHash nvarchar(max) NOT NULL,
                    AuthProvider nvarchar(32) NOT NULL,
                    GoogleSubject nvarchar(128) NULL,
                    GoogleSignInToken nvarchar(max) NULL,
                    FullName nvarchar(200) NOT NULL,
                    EmailConfirmed bit NOT NULL CONSTRAINT DF_Ec_Admin_EmailConfirmed DEFAULT (0),
                    IsBlocked bit NOT NULL CONSTRAINT DF_Ec_Admin_IsBlocked DEFAULT (0),
                    BlockedAt datetime2 NULL,
                    LoyaltyPoints int NOT NULL CONSTRAINT DF_Ec_Admin_LoyaltyPoints DEFAULT (0),
                    Phone nvarchar(32) NULL,
                    RefreshToken nvarchar(max) NULL,
                    RefreshTokenExpiresAtUtc datetime2 NULL,
                    LastLoginAt datetime2 NULL,
                    CreatedAt datetime2 NOT NULL CONSTRAINT DF_Ec_Admin_CreatedAt DEFAULT (SYSUTCDATETIME()),
                    UpdatedAt datetime2 NULL
                );
                CREATE UNIQUE INDEX IX_Ec_Admin_NormalizedEmail
                    ON dbo.Ec_Admin (NormalizedEmail);
                CREATE UNIQUE INDEX IX_Ec_Admin_GoogleSubject
                    ON dbo.Ec_Admin (GoogleSubject)
                    WHERE GoogleSubject IS NOT NULL;
                """, cancellationToken);
            return;
        }

        _logger.LogInformation("Table dbo.{Table} already exists; checking missing columns only", table);

        await EnsureColumnAsync(connection, table, "Email", "nvarchar(256) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "NormalizedEmail", "nvarchar(256) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "PasswordHash", "nvarchar(max) NOT NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "AuthProvider", "nvarchar(32) NOT NULL CONSTRAINT DF_Ec_Admin_AuthProvider DEFAULT ('Password')", cancellationToken);
        await EnsureColumnAsync(connection, table, "GoogleSubject", "nvarchar(128) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "GoogleSignInToken", "nvarchar(max) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "FullName", "nvarchar(200) NOT NULL CONSTRAINT DF_Ec_Admin_FullName DEFAULT ('')", cancellationToken);
        await EnsureColumnAsync(connection, table, "EmailConfirmed", "bit NOT NULL CONSTRAINT DF_Ec_Admin_EmailConfirmed DEFAULT (0)", cancellationToken);
        await EnsureColumnAsync(connection, table, "IsBlocked", "bit NOT NULL CONSTRAINT DF_Ec_Admin_IsBlocked DEFAULT (0)", cancellationToken);
        await EnsureColumnAsync(connection, table, "BlockedAt", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "LoyaltyPoints", "int NOT NULL CONSTRAINT DF_Ec_Admin_LoyaltyPoints DEFAULT (0)", cancellationToken);
        await EnsureColumnAsync(connection, table, "Phone", "nvarchar(32) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "RefreshToken", "nvarchar(max) NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "RefreshTokenExpiresAtUtc", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "LastLoginAt", "datetime2 NULL", cancellationToken);
        await EnsureColumnAsync(connection, table, "CreatedAt", "datetime2 NOT NULL CONSTRAINT DF_Ec_Admin_CreatedAt DEFAULT (SYSUTCDATETIME())", cancellationToken);
        await EnsureColumnAsync(connection, table, "UpdatedAt", "datetime2 NULL", cancellationToken);

        await EnsureIndexAsync(connection, table, "IX_Ec_Admin_NormalizedEmail", """
            CREATE UNIQUE INDEX IX_Ec_Admin_NormalizedEmail
                ON dbo.Ec_Admin (NormalizedEmail);
            """, cancellationToken);

        await EnsureIndexAsync(connection, table, "IX_Ec_Admin_GoogleSubject", """
            CREATE UNIQUE INDEX IX_Ec_Admin_GoogleSubject
                ON dbo.Ec_Admin (GoogleSubject)
                WHERE GoogleSubject IS NOT NULL;
            """, cancellationToken);
    }

    private async Task EnsureBusinessTablesAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        // ترقية الجداول القديمة (أسماء بدون Ec_...) لاصطلاح التسمية الجديد مع الحفاظ على البيانات
        await RenameTableIfNeededAsync(connection, "Orders", "Ec_Orders", cancellationToken);
        await RenameTableIfNeededAsync(connection, "OrderItems", "Ec_OrderItems", cancellationToken);
        await RenameTableIfNeededAsync(connection, "OrderHistoryEntries", "Ec_OrderHistoryEntries", cancellationToken);
        // ====== EC_Groups ======
        await CreateTableIfMissingAsync(connection, "EC_Groups", cancellationToken, """
            CREATE TABLE dbo.EC_Groups (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EC_Groups PRIMARY KEY,
                ServerId int NOT NULL,
                Code nvarchar(50) NOT NULL,
                Name nvarchar(200) NOT NULL,
                GroupImg nvarchar(500) NULL,
                Status int NOT NULL CONSTRAINT DF_EC_Groups_Status DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_EC_Groups_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_EC_Groups_Code ON dbo.EC_Groups (Code);
            CREATE INDEX IX_EC_Groups_ServerId ON dbo.EC_Groups (ServerId);
            """);

        // ====== EC_Products ======
        await CreateTableIfMissingAsync(connection, "EC_Products", cancellationToken, """
            CREATE TABLE dbo.EC_Products (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_EC_Products PRIMARY KEY,
                ServerId int NOT NULL,
                Code nvarchar(50) NOT NULL,
                Name nvarchar(200) NOT NULL,
                GroupID int NULL,
                Description nvarchar(max) NULL,
                Stock int NOT NULL CONSTRAINT DF_EC_Products_Stock DEFAULT (0),
                Price decimal(18,2) NOT NULL CONSTRAINT DF_EC_Products_Price DEFAULT (0),
                AvgRate float NOT NULL CONSTRAINT DF_EC_Products_AvgRate DEFAULT (0),
                ProductImg nvarchar(500) NULL,
                Status int NOT NULL CONSTRAINT DF_EC_Products_Status DEFAULT (0),
                LastUpdate datetime2 NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_EC_Products_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL,
                CONSTRAINT FK_EC_Products_Groups FOREIGN KEY (GroupID) REFERENCES dbo.EC_Groups(Id)
            );
            CREATE UNIQUE INDEX IX_EC_Products_Code ON dbo.EC_Products (Code);
            CREATE INDEX IX_EC_Products_ServerId ON dbo.EC_Products (ServerId);
            CREATE INDEX IX_EC_Products_GroupID ON dbo.EC_Products (GroupID);
            """);

        // البروسيدر يرجع itemid الأصلي — لازم عمود إضافي للعقد مع الفرونت
        await EnsureColumnAsync(connection, "EC_Products", "ItemId", "bigint NULL", cancellationToken);

        // EC_Orders is defined below as Ec_Orders in storefront order shape

        // ====== Ec_Cart — storage الوحيد للسلة (أضاف المالك له UserId 2026-10-01) ======
        await RenameTableIfNeededAsync(connection, "Cart", "Ec_Cart", cancellationToken);

        await CreateTableIfMissingAsync(connection, "Ec_Cart", cancellationToken, """
            CREATE TABLE dbo.Ec_Cart (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ec_Cart PRIMARY KEY,
                UserId nvarchar(64) NOT NULL CONSTRAINT DF_Ec_Cart_UserId DEFAULT (''),
                ProductID int NOT NULL,
                ProductServerId int NOT NULL,
                OrderID int NULL,
                Qty int NOT NULL CONSTRAINT DF_Ec_Cart_Qty DEFAULT (1),
                Price decimal(18,2) NOT NULL CONSTRAINT DF_Ec_Cart_Price DEFAULT (0),
                Total decimal(18,2) NOT NULL CONSTRAINT DF_Ec_Cart_Total DEFAULT (0),
                Notes nvarchar(max) NULL,
                Status bit NOT NULL CONSTRAINT DF_Ec_Cart_Status DEFAULT (1),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_Ec_Cart_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL,
                CONSTRAINT FK_Ec_Cart_Products FOREIGN KEY (ProductID) REFERENCES dbo.EC_Products(Id) ON DELETE CASCADE,
                CONSTRAINT FK_Ec_Cart_Orders FOREIGN KEY (OrderID) REFERENCES dbo.EC_Orders(Id) ON DELETE SET NULL
            );
            CREATE INDEX IX_Ec_Cart_ProductID_OrderID ON dbo.Ec_Cart (ProductID, OrderID);
            CREATE INDEX IX_Ec_Cart_OrderID ON dbo.Ec_Cart (OrderID);
            CREATE INDEX IX_Ec_Cart_UserId_ProductID ON dbo.Ec_Cart (UserId, ProductID);
            """);

        await EnsureColumnAsync(connection, "Ec_Cart", "UserId", "nvarchar(64) NOT NULL CONSTRAINT DF_Ec_Cart_UserId DEFAULT ('')", cancellationToken);
        await EnsureColumnAsync(connection, "Ec_Cart", "Status", "bit NOT NULL CONSTRAINT DF_Ec_Cart_Status DEFAULT (1)", cancellationToken);
        await ExecuteAsync(connection, """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ec_Cart_UserId_ProductID' AND object_id = OBJECT_ID('dbo.Ec_Cart'))
                CREATE INDEX IX_Ec_Cart_UserId_ProductID ON dbo.Ec_Cart (UserId, ProductID);
            """, cancellationToken);

        await RenameTableIfNeededAsync(connection, "Coupons", "Ec_Coupons", cancellationToken);
        await RenameTableIfNeededAsync(connection, "ShippingZones", "Ec_ShippingZones", cancellationToken);
        await RenameTableIfNeededAsync(connection, "Reviews", "Ec_Reviews", cancellationToken);
        await RenameTableIfNeededAsync(connection, "WishlistItems", "Ec_WishlistItems", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AbandonedCarts", "Ec_AbandonedCarts", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AbandonedCartItems", "Ec_AbandonedCartItems", cancellationToken);
        await RenameTableIfNeededAsync(connection, "ActivityLogs", "Ec_ActivityLogs", cancellationToken);
        await RenameTableIfNeededAsync(connection, "StoreSettingsList", "Ec_StoreSettingsList", cancellationToken);
        await RenameTableIfNeededAsync(connection, "UserAddresses", "Ec_UserAddresses", cancellationToken);
        await RenameTableIfNeededAsync(connection, "StockOverrides", "Ec_StockOverrides", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AnalyticsSearches", "Ec_AnalyticsSearches", cancellationToken);
        await RenameTableIfNeededAsync(connection, "AnalyticsProductViews", "Ec_AnalyticsProductViews", cancellationToken);

        // ====== Orders subsystem ======
        await DropEmptyTableIfShapeChangedAsync(connection, "Ec_Orders", "OrderNumber", null, cancellationToken);
        await CreateTableIfMissingAsync(connection, "Ec_Orders", cancellationToken, """
            CREATE TABLE dbo.Ec_Orders (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
                OrderNumber nvarchar(50) NOT NULL,
                UserId int NULL,
                Status int NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (0),
                CancelReason nvarchar(500) NULL,
                InternalNote nvarchar(1000) NULL,
                CustomerName nvarchar(200) NOT NULL,
                CustomerPhone nvarchar(50) NOT NULL,
                CustomerEmail nvarchar(256) NULL,
                Governorate nvarchar(100) NULL,
                AddressDetails nvarchar(max) NULL,
                Latitude float NULL,
                Longitude float NULL,
                PaymentMethod nvarchar(100) NOT NULL CONSTRAINT DF_Orders_PaymentMethod DEFAULT ('cod'),
                Notes nvarchar(max) NULL,
                CouponCode nvarchar(50) NULL,
                DiscountAmount decimal(18,2) NOT NULL CONSTRAINT DF_Orders_DiscountAmount DEFAULT (0),
                ShippingCost decimal(18,2) NOT NULL CONSTRAINT DF_Orders_ShippingCost DEFAULT (0),
                Subtotal decimal(18,2) NOT NULL CONSTRAINT DF_Orders_Subtotal DEFAULT (0),
                Total decimal(18,2) NOT NULL CONSTRAINT DF_Orders_Total DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_Orders_OrderNumber ON dbo.Ec_Orders (OrderNumber);
            CREATE INDEX IX_Orders_CreatedAt ON dbo.Ec_Orders (CreatedAt DESC);
            CREATE INDEX IX_Orders_Status ON dbo.Ec_Orders (Status);
            CREATE INDEX IX_Orders_UserId ON dbo.Ec_Orders (UserId);
            """);

        await EnsureColumnAsync(connection, "Ec_Orders", "Notes", "nvarchar(max) NULL", cancellationToken);
        await WidenColumnAsync(connection, "Ec_Orders", "PaymentMethod", "nvarchar(100) NOT NULL", 100, cancellationToken);
        await WidenColumnAsync(connection, "Ec_Orders", "AddressDetails", "nvarchar(max) NULL", 4000, cancellationToken);
        await EnsureColumnAsync(connection, "Ec_StoreSettingsList", "ExtraJson", "nvarchar(max) NULL", cancellationToken);

        await DropEmptyTableIfShapeChangedAsync(connection, "Ec_OrderItems", "ProductId", "int", cancellationToken);
        await CreateTableIfMissingAsync(connection, "Ec_OrderItems", cancellationToken, """
            CREATE TABLE dbo.Ec_OrderItems (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
                OrderId int NOT NULL,
                ProductId nvarchar(50) NOT NULL,
                ProductName nvarchar(200) NOT NULL,
                ProductImage nvarchar(500) NULL,
                UnitPrice decimal(18,2) NOT NULL,
                Quantity int NOT NULL,
                SelectedColor nvarchar(50) NULL,
                SelectedSize nvarchar(50) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_OrderItems_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL,
                CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Ec_Orders(Id) ON DELETE CASCADE
            );
            CREATE INDEX IX_OrderItems_OrderId ON dbo.Ec_OrderItems (OrderId);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_OrderHistoryEntries", cancellationToken, """
            CREATE TABLE dbo.Ec_OrderHistoryEntries (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderHistoryEntries PRIMARY KEY,
                OrderId int NOT NULL,
                Action nvarchar(500) NOT NULL,
                Actor nvarchar(200) NOT NULL,
                Type nvarchar(100) NOT NULL,
                NewStatus nvarchar(50) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_OrderHistoryEntries_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL,
                CONSTRAINT FK_OrderHistoryEntries_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Ec_Orders(Id) ON DELETE CASCADE
            );
            CREATE INDEX IX_OrderHistoryEntries_OrderId ON dbo.Ec_OrderHistoryEntries (OrderId);
            """);

        // ====== Catalog ======
        // EC_Groups / EC_Products (الشكل الصحيح) تمّ إنشاؤهما أعلى؛ الأقسام تُشتق من EC_Groups مباشرة.
        // Ec_Categories وEC_Rating وEc_CartItems: جداول متقاعدة يهبطها DropObsoleteTablesIfEmptyAsync أدناه.

        // ====== Marketing & fulfilment ======
        await CreateTableIfMissingAsync(connection, "Ec_Coupons", cancellationToken, """
            CREATE TABLE dbo.Ec_Coupons (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_Coupons PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                Code nvarchar(50) NOT NULL,
                DiscountPercent decimal(5,2) NOT NULL CONSTRAINT DF_Coupons_DiscountPercent DEFAULT (0),
                IsActive bit NOT NULL CONSTRAINT DF_Coupons_IsActive DEFAULT (1),
                ExpiresAt datetime2 NULL,
                MaxUses int NULL,
                UsedCount int NOT NULL CONSTRAINT DF_Coupons_UsedCount DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_Coupons_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_Coupons_Code ON dbo.Ec_Coupons (Code);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_ShippingZones", cancellationToken, """
            CREATE TABLE dbo.Ec_ShippingZones (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_ShippingZones PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                Code nvarchar(50) NOT NULL,
                Name nvarchar(200) NOT NULL,
                Price decimal(18,2) NOT NULL CONSTRAINT DF_ShippingZones_Price DEFAULT (0),
                Active bit NOT NULL CONSTRAINT DF_ShippingZones_Active DEFAULT (1),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_ShippingZones_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_ShippingZones_Code ON dbo.Ec_ShippingZones (Code);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_Reviews", cancellationToken, """
            CREATE TABLE dbo.Ec_Reviews (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                ExternalId nvarchar(200) NOT NULL,
                ProductId nvarchar(100) NOT NULL,
                OrderId nvarchar(100) NULL,
                Rating int NOT NULL CONSTRAINT DF_Reviews_Rating DEFAULT (0),
                Comment nvarchar(max) NULL,
                CustomerName nvarchar(200) NOT NULL CONSTRAINT DF_Reviews_CustomerName DEFAULT (N'عميل مميز'),
                Approved bit NOT NULL CONSTRAINT DF_Reviews_Approved DEFAULT (0),
                Date nvarchar(50) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE INDEX IX_Reviews_ExternalId ON dbo.Ec_Reviews (ExternalId);
            CREATE INDEX IX_Reviews_ProductId ON dbo.Ec_Reviews (ProductId);
            """);

        // ====== Customer baskets ======
        // السلة صارت على Ec_Cart (أعلى)؛ Ec_CartItems متقاعد ويُهبط إن كان فاضي.

        await DropEmptyTableIfShapeChangedAsync(connection, "Ec_WishlistItems", "UserId", "uniqueidentifier", cancellationToken);
        await CreateTableIfMissingAsync(connection, "Ec_WishlistItems", cancellationToken, """
            CREATE TABLE dbo.Ec_WishlistItems (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_WishlistItems PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                UserId nvarchar(64) NOT NULL,
                ProductId nvarchar(50) NOT NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_WishlistItems_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_WishlistItems_UserId_ProductId ON dbo.Ec_WishlistItems (UserId, ProductId);
            """);

        await DropEmptyTableIfShapeChangedAsync(connection, "Ec_AbandonedCarts", "UserId", "uniqueidentifier", cancellationToken);
        await CreateTableIfMissingAsync(connection, "Ec_AbandonedCarts", cancellationToken, """
            CREATE TABLE dbo.Ec_AbandonedCarts (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_AbandonedCarts PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                UserId nvarchar(64) NULL,
                CustomerName nvarchar(200) NOT NULL CONSTRAINT DF_AbandonedCarts_CustomerName DEFAULT (N'زائر المتجر'),
                CustomerPhone nvarchar(50) NULL,
                CustomerEmail nvarchar(256) NULL,
                Governorate nvarchar(100) NOT NULL CONSTRAINT DF_AbandonedCarts_Governorate DEFAULT (N'غير محدد'),
                Total decimal(18,2) NOT NULL CONSTRAINT DF_AbandonedCarts_Total DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_AbandonedCarts_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            """);

        await CreateTableIfMissingAsync(connection, "Ec_AbandonedCartItems", cancellationToken, """
            CREATE TABLE dbo.Ec_AbandonedCartItems (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_AbandonedCartItems PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                AbandonedCartId uniqueidentifier NOT NULL,
                ProductName nvarchar(200) NOT NULL,
                Price decimal(18,2) NOT NULL CONSTRAINT DF_AbandonedCartItems_Price DEFAULT (0),
                Quantity int NOT NULL,
                Image nvarchar(500) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_AbandonedCartItems_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL,
                CONSTRAINT FK_AbandonedCartItems_AbandonedCarts FOREIGN KEY (AbandonedCartId) REFERENCES dbo.Ec_AbandonedCarts(Id) ON DELETE CASCADE
            );
            CREATE INDEX IX_AbandonedCartItems_AbandonedCartId ON dbo.Ec_AbandonedCartItems (AbandonedCartId);
            """);

        // ====== Admin / settings / analytics ======
        await CreateTableIfMissingAsync(connection, "Ec_ActivityLogs", cancellationToken, """
            CREATE TABLE dbo.Ec_ActivityLogs (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_ActivityLogs PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                ActorName nvarchar(200) NOT NULL,
                Action nvarchar(500) NOT NULL,
                EntityType nvarchar(100) NULL,
                EntityId nvarchar(100) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_ActivityLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            """);

        await CreateTableIfMissingAsync(connection, "Ec_StoreSettingsList", cancellationToken, """
            CREATE TABLE dbo.Ec_StoreSettingsList (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_StoreSettingsList PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                StoreName nvarchar(200) NOT NULL,
                StoreTitle nvarchar(200) NOT NULL,
                PromoTagline nvarchar(500) NULL,
                LogoUrl nvarchar(500) NULL,
                PrimaryColor nvarchar(50) NULL,
                FreeShippingMin decimal(18,2) NOT NULL CONSTRAINT DF_StoreSettingsList_FreeShippingMin DEFAULT (0),
                AnnouncementText nvarchar(max) NULL,
                AnnouncementEnabled bit NOT NULL CONSTRAINT DF_StoreSettingsList_AnnouncementEnabled DEFAULT (0),
                ExtraJson nvarchar(max) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_StoreSettingsList_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            """);

        await ConvertUserAddressIdToIntIdentityAsync(connection, cancellationToken);
        await CreateTableIfMissingAsync(connection, "Ec_UserAddresses", cancellationToken, UserAddressTableDdl);

        await CreateTableIfMissingAsync(connection, "Ec_StockOverrides", cancellationToken, """
            CREATE TABLE dbo.Ec_StockOverrides (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_StockOverrides PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                ItemCode nvarchar(100) NOT NULL,
                Quantity decimal(18,2) NOT NULL CONSTRAINT DF_StockOverrides_Quantity DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_StockOverrides_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_StockOverrides_ItemCode ON dbo.Ec_StockOverrides (ItemCode);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_AnalyticsSearches", cancellationToken, """
            CREATE TABLE dbo.Ec_AnalyticsSearches (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_AnalyticsSearches PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                Term nvarchar(200) NOT NULL,
                Count int NOT NULL CONSTRAINT DF_AnalyticsSearches_Count DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_AnalyticsSearches_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_AnalyticsSearches_Term ON dbo.Ec_AnalyticsSearches (Term);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_AnalyticsProductViews", cancellationToken, """
            CREATE TABLE dbo.Ec_AnalyticsProductViews (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_AnalyticsProductViews PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
                ProductId nvarchar(100) NOT NULL,
                Count int NOT NULL CONSTRAINT DF_AnalyticsProductViews_Count DEFAULT (0),
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_AnalyticsProductViews_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_AnalyticsProductViews_ProductId ON dbo.Ec_AnalyticsProductViews (ProductId);
            """);

        await CreateTableIfMissingAsync(connection, "Ec_ErpPostings", cancellationToken, """
            CREATE TABLE dbo.Ec_ErpPostings (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ErpPostings PRIMARY KEY,
                OrderId int NOT NULL,
                ErpHeaderId bigint NULL,
                Status nvarchar(20) NOT NULL CONSTRAINT DF_ErpPostings_Status DEFAULT ('Pending'),
                Attempts int NOT NULL CONSTRAINT DF_ErpPostings_Attempts DEFAULT (0),
                LastError nvarchar(max) NULL,
                CreatedAt datetime2 NOT NULL CONSTRAINT DF_ErpPostings_CreatedAt DEFAULT (SYSUTCDATETIME()),
                UpdatedAt datetime2 NULL
            );
            CREATE UNIQUE INDEX IX_ErpPostings_OrderId ON dbo.Ec_ErpPostings (OrderId);
            """);

        // ====== جداول متقاعدة بقرار المالك (2026-10-01) — تُهبط فقط إن كانت فارغة ومافيش مرجع لها ======
        await DropUnusedTableIfEmptyAsync(connection, "Ec_CartItems", cancellationToken);
        await DropUnusedTableIfEmptyAsync(connection, "EC_Rating", cancellationToken);
        await DropUnusedTableIfEmptyAsync(connection, "Ec_Categories", cancellationToken);
    }

    private async Task DropUnusedTableIfEmptyAsync(SqlConnection connection, string table, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, table, cancellationToken))
            return;

        await using (var count = connection.CreateCommand())
        {
            count.CommandText = $"SELECT COUNT(*) FROM dbo.[{table}];";
            var rows = Convert.ToInt64(await count.ExecuteScalarAsync(cancellationToken) ?? 0L);
            if (rows > 0)
            {
                _logger.LogWarning("Retired table dbo.{Table} still has {Rows} rows — keeping it untouched.", table, rows);
                return;
            }
        }

        await using (var refs = connection.CreateCommand())
        {
            refs.CommandText = "SELECT COUNT(*) FROM sys.foreign_keys WHERE referenced_object_id = OBJECT_ID(@t);";
            refs.Parameters.AddWithValue("@t", $"dbo.{table}");
            var incoming = Convert.ToInt64(await refs.ExecuteScalarAsync(cancellationToken) ?? 0L);
            if (incoming > 0)
            {
                _logger.LogWarning("Retired table dbo.{Table} is referenced by {Count} FK(s) — keeping it.", table, incoming);
                return;
            }
        }

        _logger.LogInformation("Dropping retired empty table dbo.{Table}", table);
        await ExecuteAsync(connection, $"DROP TABLE dbo.[{table}];", cancellationToken);
    }

    private async Task CreateTableIfMissingAsync(SqlConnection connection, string table, CancellationToken cancellationToken, string createSql)
    {
        if (await TableExistsAsync(connection, table, cancellationToken))
        {
            _logger.LogInformation("Table dbo.{Table} already exists; skipping.", table);
            return;
        }

        _logger.LogInformation("Creating table dbo.{Table}", table);
        await ExecuteAsync(connection, createSql, cancellationToken);
    }
}
