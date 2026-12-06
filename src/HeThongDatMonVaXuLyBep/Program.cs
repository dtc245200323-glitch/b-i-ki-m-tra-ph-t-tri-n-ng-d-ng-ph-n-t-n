using HeThongDatMonVaXuLyBep.Data;
using HeThongDatMonVaXuLyBep.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Tính đường dẫn từ project API để đổi thư mục terminal không đổi database.
var connectionString = builder.Configuration.GetConnectionString("OrderingDatabase")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:OrderingDatabase.");
var sqlite = new SqliteConnectionStringBuilder(connectionString);
if (string.IsNullOrWhiteSpace(sqlite.DataSource) || sqlite.DataSource == ":memory:")
    throw new InvalidOperationException("Tuần 1 cần database SQLite lưu trên đĩa.");
sqlite.DataSource = Path.GetFullPath(sqlite.DataSource, builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(sqlite.DataSource)!);
builder.Services.AddDbContext<OrderingDbContext>(options => options.UseSqlite(sqlite.ConnectionString));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
    await DatabaseInitializer.InitializeAsync(database);
}

// Trả DTO thay vì entity nội bộ. Chỉ đọc dữ liệu từ SQLite.
app.MapGet("/menu", async (OrderingDbContext database, CancellationToken cancellationToken) =>
{
    var menu = await database.MenuItems.AsNoTracking()
        .OrderBy(item => item.Id)
        .Select(item => new MenuItemDto(item.Id, item.Name, item.Description,
            item.Category, item.Price, item.IsAvailable))
        .ToListAsync(cancellationToken);
    return Results.Ok(menu);
});

app.MapPost("/orders", async (
    CreateOrderRequest request,
    OrderingDbContext database,
    CancellationToken cancellationToken) =>
{
    var customerName = request.CustomerName?.Trim();
    var customerPhone = request.CustomerPhone?.Trim();
    if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > 150)
        return Results.BadRequest(new ApiError("INVALID_CUSTOMER_NAME", "Tên khách hàng là bắt buộc và tối đa 150 ký tự."));
    if (string.IsNullOrWhiteSpace(customerPhone) || customerPhone.Length > 30)
        return Results.BadRequest(new ApiError("INVALID_CUSTOMER_PHONE", "Số điện thoại là bắt buộc và tối đa 30 ký tự."));
    if (request.Items is null || request.Items.Count == 0 || request.Items.Count > 50)
        return Results.BadRequest(new ApiError("INVALID_ORDER_ITEMS", "Đơn hàng phải có từ 1 đến 50 dòng món."));
    if (request.Items.Any(item => item.MenuItemId <= 0 || item.Quantity <= 0 || item.Quantity > 100))
        return Results.BadRequest(new ApiError("INVALID_ORDER_QUANTITY", "Mã món phải dương; số lượng mỗi món từ 1 đến 100."));

    // Gộp các dòng trùng món để một đơn chỉ có một chi tiết cho mỗi món.
    var quantities = request.Items
        .GroupBy(item => item.MenuItemId)
        .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
    if (quantities.Values.Any(quantity => quantity > 100))
        return Results.BadRequest(new ApiError("INVALID_ORDER_QUANTITY", "Tổng số lượng của một món không được vượt quá 100."));

    var menuItems = await database.MenuItems
        .Where(item => quantities.Keys.Contains(item.Id))
        .ToDictionaryAsync(item => item.Id, cancellationToken);
    var missingIds = quantities.Keys.Except(menuItems.Keys).Order().ToArray();
    if (missingIds.Length > 0)
        return Results.BadRequest(new ApiError("MENU_ITEM_NOT_FOUND", $"Không tìm thấy mã món: {string.Join(", ", missingIds)}."));
    var unavailable = menuItems.Values.Where(item => !item.IsAvailable).Select(item => item.Name).ToArray();
    if (unavailable.Length > 0)
        return Results.BadRequest(new ApiError("MENU_ITEM_UNAVAILABLE", $"Món hiện không thể đặt: {string.Join(", ", unavailable)}."));

    var order = new Order
    {
        CustomerName = customerName,
        CustomerPhone = customerPhone,
        CreatedAtUtc = DateTime.UtcNow,
        Status = OrderStatus.Pending,
        Items = quantities.Select(pair =>
        {
            var item = menuItems[pair.Key];
            return new OrderItem
            {
                MenuItemId = item.Id,
                MenuItemName = item.Name,
                UnitPrice = item.Price,
                Quantity = pair.Value
            };
        }).OrderBy(item => item.MenuItemId).ToList()
    };

    database.Orders.Add(order);
    await database.SaveChangesAsync(cancellationToken);
    var dto = ToOrderDto(order);
    return Results.Created($"/orders/{order.Id}", dto);
});

app.MapGet("/orders", async (OrderingDbContext database, CancellationToken cancellationToken) =>
{
    var orders = await database.Orders.AsNoTracking()
        .OrderByDescending(order => order.CreatedAtUtc)
        .ThenBy(order => order.Id)
        .Include(order => order.Items)
        .ToListAsync(cancellationToken);
    return Results.Ok(orders.Select(ToOrderDto));
});

app.MapGet("/orders/{id:guid}", async (
    Guid id,
    OrderingDbContext database,
    CancellationToken cancellationToken) =>
{
    var order = await database.Orders.AsNoTracking()
        .Include(order => order.Items)
        .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
    return order is null ? Results.NotFound(new ApiError("ORDER_NOT_FOUND", "Không tìm thấy đơn hàng.")) : Results.Ok(order);
});

app.Run();

static OrderDto ToOrderDto(Order order)
{
    var items = order.Items.Select(item => new OrderLineDto(item.MenuItemId,
        item.MenuItemName, item.UnitPrice, item.Quantity, item.UnitPrice * item.Quantity)).ToArray();
    return new OrderDto(order.Id, order.CustomerName, order.CustomerPhone,
        order.CreatedAtUtc, order.Status.ToString(), items.Sum(item => item.LineTotal), items);
}

public record ApiError(string Code, string Message);
