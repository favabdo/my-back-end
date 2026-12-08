using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NileTechno.Application.Common.Interfaces;
using NileTechno.Domain.Entities;
using NileTechno.Domain.Enums;
using NileTechno.Infrastructure.Services;

namespace NileTechno.API.Controllers;

[Route("api/orders")]
public class OrdersCompatController : ApiControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly ICurrentUserService _currentUser;
    private readonly IErpSalesPostingService _erpPoster;
    private readonly EcProductCatalogQuery _catalog;
    private readonly CartStore _cart;
    private readonly IAdminAccountStore _adminStore;
    private readonly ILoginSecretHasher _hasher;

    public OrdersCompatController(IApplicationDbContext db, IEmailService email, ICurrentUserService currentUser,
        IErpSalesPostingService erpPoster, EcProductCatalogQuery catalog, CartStore cart,
        IAdminAccountStore adminStore, ILoginSecretHasher hasher)
    {
        _db = db;
        _email = email;
        _currentUser = currentUser;
        _erpPoster = erpPoster;
        _catalog = catalog;
        _cart = cart;
        _adminStore = adminStore;
        _hasher = hasher;
    }

    /// <summary>
    /// Lists orders. Passing page/pageSize returns a single page ({"items": [...], "totalCount": n, ...})
    /// so the admin screen can load a chunk at a time instead of the whole order history in one response.
    /// Without page parameters it still returns the full array (used by reports/exports).
    /// </summary>
    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null)
    {
        var query = _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.History)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            var wantedStatus = ParseStatus(status);
            query = query.Where(o => o.Status == wantedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o =>
                o.OrderNumber.Contains(term) ||
                o.CustomerName.Contains(term) ||
                o.CustomerPhone.Contains(term));
        }

        query = query.OrderByDescending(o => o.CreatedAt);

        if (page is null || pageSize is null)
        {
            var allOrders = await query.ToListAsync(ct);
            return Ok(allOrders.Select(Map));
        }

        var size = Math.Clamp(pageSize.Value, 1, 200);
        var pageNumber = Math.Max(1, page.Value);
        var totalCount = await query.CountAsync(ct);
        var pageOrders = await query
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return Ok(new
        {
            items = pageOrders.Select(Map).ToList(),
            page = pageNumber,
            pageSize = size,
            totalCount,
            totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)size))
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderCompatRequest body, CancellationToken ct)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(body.CustomerName ?? body.Name))
            errors.Add("اسم العميل مطلوب");
        if (string.IsNullOrWhiteSpace(body.CustomerPhone ?? body.Phone))
            errors.Add("رقم الموبايل مطلوب");
        if (string.IsNullOrWhiteSpace(body.Governorate))
            errors.Add("منطقة/محافظة التوصيل مطلوبة");
        if (string.IsNullOrWhiteSpace(body.Address ?? body.AddressDetails ?? body.CustomerAddress))
            errors.Add("عنوان التوصيل مطلوب");
        if (body.Items is null || body.Items.Count == 0)
            errors.Add("اختار منتج واحد على الأقل قبل تأكيد الأوردر");
        else
            foreach (var (idx, item) in body.Items.Select((it, i) => (i + 1, it)))
            {
                if (string.IsNullOrWhiteSpace(item.ProductId))
                    errors.Add($"المنتج رقم {idx} في الأوردر بدون كود تعريف");
                if (item.Quantity <= 0)
                    errors.Add($"المنتج رقم {idx} في الأوردر كميته غير صحيحة");
            }
        if (errors.Count > 0)
            return BadRequest(new { success = false, errors });

        var wantedCodes = body.Items!.Select(i => i.ProductId!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var activeProducts = await _catalog.GetProductsByCodesAsync(wantedCodes, ct);
        foreach (var code in wantedCodes.Where(c => !activeProducts.ContainsKey(c)))
            errors.Add($"المنتج '{code}' غير موجود أو غير متاح حاليًا");
        if (errors.Count > 0)
            return BadRequest(new { success = false, errors });

        var uniqueHex = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
        var orderNumber = "ORD-" + DateTime.UtcNow.ToString("HHmmss") + "-" + uniqueHex;

        // Guest checkout has no token, so body.UserId stands; a signed-in caller is pinned to their own account
        // otherwise their cart rows would be stamped onto another account's order below.
        var tokenAccountId = CurrentAccountId();
        var orderUserId = !IsPrivileged && tokenAccountId > 0 ? tokenAccountId : ParseAccountId(body.UserId);

        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = orderUserId,
            CustomerName = body.CustomerName ?? body.Name ?? "",
            CustomerEmail = body.CustomerEmail ?? body.Email ?? "",
            CustomerPhone = body.CustomerPhone ?? body.Phone ?? "",
            CustomerNotes = body.CustomerNotes,
            Governorate = body.Governorate ?? "",
            AddressDetails = body.Address ?? body.AddressDetails ?? body.CustomerAddress ?? "",
            Latitude = body.Coordinates?.Lat ?? body.Latitude,
            Longitude = body.Coordinates?.Lng ?? body.Longitude,
            PaymentMethod = body.PaymentMethod ?? "cod",
            CouponCode = body.CouponCode ?? body.AppliedCouponCode,
            Total = body.Total ?? 0,
            Subtotal = body.Subtotal ?? body.Total ?? 0,
            ShippingCost = body.ShippingCost ?? 0,
            DiscountAmount = body.DiscountAmount ?? body.CouponDiscount ?? 0,
            Status = OrderStatus.Pending
        };

        if (body.Items is not null)
        {
            foreach (var item in body.Items)
            {
                order.Items.Add(new OrderItem
                {
                    ProductId = item.ProductId ?? "",
                    ProductName = item.Name ?? item.Title ?? "",
                    ProductImage = item.Image ?? "",
                    UnitPrice = item.Price ?? 0,
                    Quantity = item.Quantity <= 0 ? 1 : item.Quantity,
                    SelectedColor = item.SelectedColor,
                    SelectedSize = item.SelectedSize
                });
            }
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        // صفوف سلة العميل بتتحول لتاريخ: OrderID بيتختم والصف بيختفي من الكارت وبيفضل محفوظ
        if (order.UserId is int cartUserId)
            await _cart.StampActiveRowsAsOrdered(cartUserId.ToString(), order.Id, ct);

        // تسجّل أولًا في جداول Ec_ ثم تُفتح فاتورة ERP (TransType=3) — الخدمة لا ترمي استثناءات
        await _erpPoster.PostOrderAsync(order.Id, ct);

        return Ok(new { success = true, order = Map(order) });
    }

    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpPost("update-status")]
    public async Task<IActionResult> UpdateStatus([FromBody] UpdateOrderStatusRequest body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.OrderId) || string.IsNullOrWhiteSpace(body.NewStatus))
            return BadRequest(new { error = "orderId و newStatus مطلوبان" });

        var order = await FindOrderAsync(body.OrderId, ct);
        if (order is null)
            return NotFound(new { error = "الطلب غير موجود" });

        var targetStatus = ParseStatus(body.NewStatus);

        // الإلغاء إجراء حساس: لازم باسورد الأدمن في الهيدر قبل ما الحالة تتغير في الداتا بيز.
        if (targetStatus == OrderStatus.Canceled)
        {
            var cancelPassword = Request.Headers["X-Admin-Password"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(cancelPassword))
                return BadRequest(new { error = "اكتب باسورد الأدمن لتأكيد إلغاء الطلب" });
            if (!await AdminPasswordIsValidAsync(cancelPassword.Trim(), ct))
                return StatusCode(403, new { error = "باسورد الأدمن غير صحيح" });
        }

        var previousStatus = order.Status;
        order.Status = targetStatus;
        if (!string.IsNullOrWhiteSpace(body.CancelReason))
            order.CancelReason = body.CancelReason;

        order.History.Add(new OrderHistoryEntry
        {
            Action = $"تغيير حالة الطلب إلى: {body.NewStatus}",
            Actor = _currentUser.Email ?? "مدير النظام",
            Type = "STATUS_CHANGE",
            NewStatus = body.NewStatus
        });

        await _db.SaveChangesAsync(ct);

        await SyncErpPostingAsync(order.Id, previousStatus, order.Status, ct);

        if (!string.IsNullOrWhiteSpace(order.CustomerEmail))
            await _email.SendOrderStatusEmailAsync(order.CustomerEmail, order.CustomerName, order.OrderNumber, body.NewStatus, ct);

        return Ok(new { success = true, order = Map(order), emailSent = !string.IsNullOrWhiteSpace(order.CustomerEmail) });
    }

    /// <summary>
    /// Cancels an order for real: the caller may cancel their own order (Admin/MainAdmin any order),
    /// the status is persisted as Canceled, the reason and history are recorded, the ERP sales invoice
    /// posted for the order is reversed and the customer is notified by email.
    /// Orders that already left the warehouse (shipped/delivered) are refused.
    /// </summary>
    [Authorize]
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(string id, [FromBody] CancelOrderRequest? body, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        if (order is null)
            return NotFound(new { error = "الطلب غير موجود" });

        if (!IsPrivileged && !IsOwner(order))
            return StatusCode(403, new { error = "غير مسموح بإلغاء طلب عميل آخر" });

        if (order.Status is OrderStatus.Canceled or OrderStatus.Refunded)
            return Ok(new { success = true, alreadyCancelled = true, order = Map(order) });

        if (order.Status is not (OrderStatus.Pending or OrderStatus.Processing))
            return BadRequest(new { error = "لا يمكن إلغاء الطلب بعد شحنه. برجاء التواصل مع خدمة العملاء." });

        var previousStatus = order.Status;
        order.Status = OrderStatus.Canceled;
        order.CancelReason = string.IsNullOrWhiteSpace(body?.Reason)
            ? (IsPrivileged ? "إلغاء من لوحة الإدارة" : "إلغاء بواسطة العميل")
            : body!.Reason!.Trim();
        order.UpdatedAt = DateTime.UtcNow;

        order.History.Add(new OrderHistoryEntry
        {
            Action = IsPrivileged ? "إلغاء الطلب من لوحة الإدارة" : "إلغاء الطلب بواسطة العميل",
            Actor = _currentUser.Email ?? order.CustomerEmail ?? "العميل",
            Type = "STATUS_CHANGE",
            NewStatus = "CANCELED"
        });

        await _db.SaveChangesAsync(ct);

        // يعكس فاتورة البيع اللي اتفتحت في الـ ERP للمخزون والحسابات
        await SyncErpPostingAsync(order.Id, previousStatus, order.Status, ct);

        if (!string.IsNullOrWhiteSpace(order.CustomerEmail))
            await _email.SendOrderStatusEmailAsync(order.CustomerEmail, order.CustomerName, order.OrderNumber, "CANCELED", ct);

        return Ok(new { success = true, order = Map(order) });
    }

    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpPost("bulk-update-status")]
    public async Task<IActionResult> BulkUpdate([FromBody] BulkUpdateOrderStatusRequest body, CancellationToken ct)
    {
        if (body.OrderIds is null || body.OrderIds.Count == 0 || string.IsNullOrWhiteSpace(body.NewStatus))
            return BadRequest(new { error = "orderIds (مصفوفة) و newStatus مطلوبان" });

        var updated = new List<object>();
        var statusChanges = new List<(int OrderId, OrderStatus Previous, OrderStatus New)>();
        foreach (var idElement in body.OrderIds)
        {
            var id = ElementId(idElement);
            var order = await FindOrderAsync(id, ct);
            if (order is null)
                continue;

            var previousStatus = order.Status;
            order.Status = ParseStatus(body.NewStatus);
            statusChanges.Add((order.Id, previousStatus, order.Status));
            if (!string.IsNullOrWhiteSpace(body.CancelReason))
                order.CancelReason = body.CancelReason;

            order.History.Add(new OrderHistoryEntry
            {
                Action = $"تحديث جماعي لحالة الطلب إلى: {body.NewStatus}",
                Actor = _currentUser.Email ?? "مدير النظام",
                Type = "BULK_STATUS_CHANGE",
                NewStatus = body.NewStatus
            });

            if (!string.IsNullOrWhiteSpace(order.CustomerEmail))
                await _email.SendOrderStatusEmailAsync(order.CustomerEmail, order.CustomerName, order.OrderNumber, body.NewStatus, ct);

            updated.Add(Map(order));
        }

        await _db.SaveChangesAsync(ct);

        foreach (var change in statusChanges)
            await SyncErpPostingAsync(change.OrderId, change.Previous, change.New, ct);

        return Ok(new { success = true, updatedCount = updated.Count, orders = updated });
    }

    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpPost("update-note")]
    public async Task<IActionResult> UpdateNote([FromBody] UpdateNoteRequest body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.OrderId))
            return BadRequest(new { error = "orderId مطلوب" });

        var order = await FindOrderAsync(body.OrderId, ct);
        if (order is null)
            return NotFound(new { error = "الطلب غير موجود" });

        order.InternalNote = body.Note ?? "";
        order.UpdatedAt = DateTime.UtcNow;
        order.History.Add(new OrderHistoryEntry
        {
            Action = "تحديث ملاحظة داخلية",
            Actor = _currentUser.Email ?? "مدير النظام",
            Type = "NOTE_UPDATE",
            NewStatus = order.Status.ToString().ToUpperInvariant()
        });
        await _db.SaveChangesAsync(ct);
        return Ok(new { success = true, order = Map(order) });
    }

    /// <summary>
    /// حذف الطلب نهائياً. لازم الأدمن يكتب باسورد حسابه في الهيدر X-Admin-Password،
    /// والباسورد بيتأكد قبل أي حذف.
    /// </summary>
    [Authorize(Roles = "Admin,MainAdmin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var password = Request.Headers["X-Admin-Password"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(password))
            return BadRequest(new { error = "اكتب باسورد الأدمن لتأكيد حذف الطلب نهائياً" });

        if (!await AdminPasswordIsValidAsync(password.Trim(), ct))
            return StatusCode(403, new { error = "باسورد الأدمن غير صحيح" });

        var order = await FindOrderAsync(id, ct);
        if (order is null)
            return NotFound(new { error = "الطلب غير موجود" });

        // عكس فاتورة ERP لو كانت موجودة — لو فشلت ما نمنعش الحذف
        try
        {
            await _erpPoster.ReverseOrderAsync(order.Id, ct);
        }
        catch (Exception)
        {
            // الطلب هيتحذف برضه
        }

        // سجلات ربط الـ ERP بتمنع الحذف لو موجودة، فبنمسحها الأول
        var postings = await _db.ErpPostings.Where(p => p.OrderId == order.Id).ToListAsync(ct);
        if (postings.Count > 0)
            _db.ErpPostings.RemoveRange(postings);

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync(ct);
        return Ok(new { success = true });
    }

    private async Task<bool> AdminPasswordIsValidAsync(string password, CancellationToken ct)
    {
        var email = _currentUser.Email;
        if (!string.IsNullOrWhiteSpace(email))
        {
            var admin = await _adminStore.FindByEmailAsync(email, ct);
            if (admin is not null && _hasher.Verify(admin, password))
                return true;
        }

        if (_currentUser.AccountId is int accountId)
        {
            var account = await _db.LoginAccounts.FirstOrDefaultAsync(a => a.Id == accountId, ct);
            if (account is not null && _hasher.Verify(account, password))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Order tracking for guests: returns only the orders that match the given order number,
    /// phone or email. The full order list endpoint is admin-only, so this is the public door.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("track")]
    public async Task<IActionResult> Track([FromQuery] string? q, CancellationToken ct)
    {
        var term = (q ?? "").Trim().TrimStart('#');
        if (term.Length < 3)
            return BadRequest(new { error = "اكتب رقم الطلب أو رقم الهاتف أو البريد الإلكتروني" });

        var digits = new string(term.Where(char.IsDigit).ToArray());
        var lowered = term.ToLowerInvariant();

        var orders = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.History)
            .Where(o => o.OrderNumber.Contains(term)
                || o.CustomerName.Contains(term)
                || o.CustomerEmail.ToLower().Contains(lowered)
                || (digits.Length >= 6 && o.CustomerPhone.Replace(" ", "").Replace("-", "").Contains(digits)))
            .OrderByDescending(o => o.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        return Ok(orders.Select(Map));
    }

    private async Task SyncErpPostingAsync(int orderId, OrderStatus previous, OrderStatus current, CancellationToken ct)
    {
        var isCancelled = current is OrderStatus.Canceled or OrderStatus.Refunded;
        var wasCancelled = previous is OrderStatus.Canceled or OrderStatus.Refunded;

        if (isCancelled && !wasCancelled)
            await _erpPoster.ReverseOrderAsync(orderId, ct);
        else if (!isCancelled && wasCancelled)
            await _erpPoster.RestoreOrderAsync(orderId, ct);
    }

    [Authorize]
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> ListForAccount(int userId, CancellationToken ct)
    {
        if (!IsPrivileged && CurrentAccountId() != userId)
            return StatusCode(403, new { error = "غير مسموح الاطلاع على أوردرات عميل آخر" });

        var orders = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.History)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
        return Ok(orders.Select(Map));
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        if (order is null)
            return NotFound(new { error = "الطلب غير موجود" });

        if (!IsPrivileged && !IsOwner(order))
            return StatusCode(403, new { error = "غير مسموح الاطلاع على أوردر عميل آخر" });

        return Ok(Map(order));
    }

    private int CurrentAccountId() =>
        int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : -1;

    private bool IsOwner(Order order) =>
        order.UserId == CurrentAccountId()
        || (!string.IsNullOrWhiteSpace(order.CustomerEmail)
            && string.Equals(order.CustomerEmail,
                User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value,
                StringComparison.OrdinalIgnoreCase));

    private async Task<Order?> FindOrderAsync(string orderId, CancellationToken ct) =>
        await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.History)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderId || o.Id.ToString() == orderId, ct);

    private static OrderStatus ParseStatus(string value)
    {
        var key = value.Trim().Replace("-", "").Replace("_", "").ToUpperInvariant();
        return key switch
        {
            "PENDING" or "CREATED" or "RECEIVED" => OrderStatus.Pending,
            "PROCESSING" or "PREPARING" or "CONFIRMED" or "APPROVED" => OrderStatus.Processing,
            "PACKED" or "READY" => OrderStatus.Packed,
            "SHIPPED" or "INTRANSIT" => OrderStatus.Shipped,
            "OUTFORDELIVERY" => OrderStatus.OutForDelivery,
            // "تم الإقفال" in the admin panel is the same final state as delivered in the database.
            "DELIVERED" or "COMPLETED" or "CLOSED" or "DONE" or "FINISHED" => OrderStatus.Delivered,
            "CANCELED" or "CANCELLED" => OrderStatus.Canceled,
            "REFUNDED" => OrderStatus.Refunded,
            _ => OrderStatus.Pending
        };
    }

    /// <summary>رقم الطلب قد يوصل كرقم JSON أو كنص — بنتعامل مع الاتنين.</summary>
    private static string ElementId(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? "",
        JsonValueKind.Number => element.TryGetInt64(out var longValue)
            ? longValue.ToString(CultureInfo.InvariantCulture)
            : element.GetDouble().ToString(CultureInfo.InvariantCulture),
        _ => ""
    };

    private static int? ParseAccountId(object? value) => value switch
    {
        null => null,
        int i => i,
        long l => (int)l,
        System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.Number && je.TryGetInt32(out var n) => n,
        System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.String
            && int.TryParse(je.GetString(), out var s) => s,
        string str when int.TryParse(str, out var p) => p,
        _ => null
    };

    private static object Map(Order o) => new
    {
        id = o.Id,
        orderNumber = o.OrderNumber,
        userId = o.UserId,
        status = o.Status.ToString().ToUpperInvariant(),
        cancelReason = o.CancelReason,
        internalNote = o.InternalNote,
        customerName = o.CustomerName,
        customerEmail = o.CustomerEmail,
        customerPhone = o.CustomerPhone,
        customerNotes = o.CustomerNotes,
        governorate = o.Governorate,
        customerAddress = o.AddressDetails,
        addressDetails = o.AddressDetails,
        latitude = o.Latitude,
        longitude = o.Longitude,
        paymentMethod = o.PaymentMethod,
        couponCode = o.CouponCode,
        discountAmount = o.DiscountAmount,
        subtotal = o.Subtotal,
        shippingCost = o.ShippingCost,
        total = o.Total,
        date = o.CreatedAt,
        createdAt = o.CreatedAt,
        updatedAt = o.UpdatedAt,
        items = o.Items.Select(i => new
        {
            productId = i.ProductId,
            name = i.ProductName,
            price = i.UnitPrice,
            quantity = i.Quantity,
            image = i.ProductImage,
            selectedColor = i.SelectedColor,
            selectedSize = i.SelectedSize
        }),
        history = o.History.Select(h => new
        {
            action = h.Action,
            actor = h.Actor,
            type = h.Type,
            newStatus = h.NewStatus,
            timestamp = h.CreatedAt
        })
    };
}

public class CreateOrderCompatRequest
{
    public object? UserId { get; set; }
    public string? Name { get; set; }
    public string? CustomerName { get; set; }
    public string? Email { get; set; }
    public string? CustomerEmail { get; set; }
    public string? Phone { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerNotes { get; set; }
    public string? Governorate { get; set; }
    public string? Address { get; set; }
    public string? AddressDetails { get; set; }
    public OrderCoordinatesDto? Coordinates { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? PaymentMethod { get; set; }
    public string? CouponCode { get; set; }
    public string? AppliedCouponCode { get; set; }
    public decimal? CouponDiscount { get; set; }
    public decimal? Total { get; set; }
    public decimal? Subtotal { get; set; }
    public decimal? ShippingCost { get; set; }
    public decimal? DiscountAmount { get; set; }
    public List<CreateOrderItemCompatRequest>? Items { get; set; }
}

public class OrderCoordinatesDto
{
    public double? Lat { get; set; }
    public double? Lng { get; set; }
}

public class CreateOrderItemCompatRequest
{
    public string? ProductId { get; set; }
    public string? Name { get; set; }
    public string? Title { get; set; }
    public string? Image { get; set; }
    public decimal? Price { get; set; }
    public int Quantity { get; set; }
    public string? SelectedColor { get; set; }
    public string? SelectedSize { get; set; }
}

public class UpdateNoteRequest
{
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? OrderId { get; set; }
    public string? Note { get; set; }
}

public class UpdateOrderStatusRequest
{
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? OrderId { get; set; }
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? NewStatus { get; set; }
    public string? CancelReason { get; set; }
}

public class CancelOrderRequest
{
    public string? Reason { get; set; }
}

public class BulkUpdateOrderStatusRequest
{
    // الواجهة بتبعت أرقام الطلبات كأرقام أو نصوص — بنقبل الاتنين
    public List<JsonElement>? OrderIds { get; set; }
    public string? NewStatus { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>
/// بيقرأ رقم JSON أو نص أو boolean كـ string، عشان رقم الطلب اللي جاي من الواجهة
/// كـ number ما يرفضش الطلب بخطأ تنسيق (كان سبب: خطأ أثناء تحديث حالة الطلب).
/// </summary>
public sealed class FlexibleStringConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.Number:
                return reader.TryGetInt64(out var longValue)
                    ? longValue.ToString(CultureInfo.InvariantCulture)
                    : reader.GetDouble().ToString(CultureInfo.InvariantCulture);
            case JsonTokenType.True:
                return "true";
            case JsonTokenType.False:
                return "false";
            default:
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}
