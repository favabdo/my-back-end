/* ============================================================================
   إنشاء أول حساب أدمن في جدول dbo.Ec_Admin
   ----------------------------------------------------------------------------
   - شغّل الـ API مرة واحدة الأول عشان SqlSchemaBootstrapper ينشئ جدول Ec_Admin،
     أو شغّل الـ CREATE TABLE اللي تحت لو الجدول لسه مش موجود.
   - الإيميل هنا لازم يطابق إعداد Admins:MainAdminEmails في appsettings عشان
     الحساب ياخد رول MainAdmin. أي إيميل تاني هياخد Admin.
   - كلمة المرور الافتراضية: Admin@12345  (غيّرها بعد أول دخول)
   - الهاش محسوب بنفس PasswordHasher<AdminAccount> بتاع ASP.NET Identity
     (PBKDF2-HMAC-SHA512 / 100,000 iterations / 128-bit salt / 256-bit subkey).
     لتغيير كلمة المرور استخدم: node scripts/generate-admin-password-hash.mjs "NewPassword"
     ثم حط الناتج في @PasswordHash.
   ============================================================================ */

SET NOCOUNT ON;

DECLARE @Email        nvarchar(256) = N'abdallah666mo@gmail.com';
DECLARE @FullName     nvarchar(200) = N'المدير الرئيسي';
DECLARE @PasswordHash nvarchar(max) =
    N'AQAAAAIAAYagAAAAEJifoWGuJekdDie/4ovwMtBl5LkEcM6tabXJn6oTKkohHFFtGjwGP7IhzTIAvyfPTA==';

-- نفس تطبيع EmailNormalizer: Trim + Lower
SET @Email = LOWER(LTRIM(RTRIM(@Email)));

-- لو الجدول مش موجود، ينشئه بنفس الـ DDL اللي في SqlSchemaBootstrapper
IF OBJECT_ID(N'dbo.Ec_Admin', N'U') IS NULL
BEGIN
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
    PRINT 'تم إنشاء جدول dbo.Ec_Admin.';
END

IF EXISTS (SELECT 1 FROM dbo.Ec_Admin WHERE NormalizedEmail = @Email)
BEGIN
    PRINT 'يوجد حساب أدمن بالفعل بنفس الإيميل. لم يتم إضافة أي شيء.';
END
ELSE
BEGIN
    INSERT INTO dbo.Ec_Admin
        (Email, NormalizedEmail, PasswordHash, AuthProvider, FullName,
         EmailConfirmed, IsBlocked, LoyaltyPoints, CreatedAt)
    VALUES
        (@Email, @Email, @PasswordHash, N'Password', @FullName,
         1, 0, 0, SYSUTCDATETIME());

    PRINT 'تم إنشاء أول حساب أدمن: ' + @Email;
    PRINT 'كلمة المرور الافتراضية: Admin@12345 — غيّرها بعد أول دخول.';
END
