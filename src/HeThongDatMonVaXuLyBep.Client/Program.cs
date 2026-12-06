using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HeThongDatMonVaXuLyBep.Client.Models;

Console.OutputEncoding = Encoding.UTF8;
var address = args.Length > 0 ? args[0] : "http://localhost:5081";
if (!Uri.TryCreate(address, UriKind.Absolute, out var baseUri)
    || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
{
    Console.Error.WriteLine("Địa chỉ API không hợp lệ. Ví dụ: http://localhost:5081");
    return 1;
}

using var httpClient = new HttpClient { BaseAddress = baseUri, Timeout = TimeSpan.FromSeconds(10) };
var vietnamese = CultureInfo.GetCultureInfo("vi-VN");

try
{
    while (true)
    {
        Console.WriteLine("\n=== HỆ THỐNG ĐẶT MÓN ===");
        Console.WriteLine("1. Xem thực đơn");
        Console.WriteLine("2. Đặt món");
        Console.WriteLine("3. Xem danh sách đơn");
        Console.WriteLine("4. Xem chi tiết đơn");
        Console.WriteLine("0. Thoát");
        Console.Write("Chọn chức năng: ");
        switch (Console.ReadLine()?.Trim())
        {
            case "1": await ShowMenuAsync(); break;
            case "2": await CreateOrderAsync(); break;
            case "3": await ShowOrdersAsync(); break;
            case "4": await ShowOrderAsync(); break;
            case "0": return 0;
            default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
        }
    }
}
catch (HttpRequestException)
{
    Console.Error.WriteLine("Không kết nối được API. Hãy kiểm tra máy chủ và địa chỉ API.");
    return 1;
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("Yêu cầu quá thời gian chờ 10 giây.");
    return 1;
}
catch (JsonException)
{
    Console.Error.WriteLine("API trả về JSON không đúng định dạng mong đợi.");
    return 1;
}

async Task ShowMenuAsync()
{
    using var response = await httpClient.GetAsync("/menu");
    if (!await EnsureSuccessAsync(response)) return;
    var menu = await response.Content.ReadFromJsonAsync<List<MenuItemDto>>() ?? [];
    if (menu.Count == 0) { Console.WriteLine("Thực đơn hiện chưa có món ăn."); return; }
    Console.WriteLine("\nTHỰC ĐƠN");
    foreach (var item in menu)
        Console.WriteLine($"{item.Id}. {item.Name} | {item.Category} | {item.Price.ToString("N0", vietnamese)} VND | {(item.IsAvailable ? "Còn món" : "Tạm hết")}");
}

async Task CreateOrderAsync()
{
    var menuResponse = await httpClient.GetAsync("/menu");
    if (!await EnsureSuccessAsync(menuResponse)) { menuResponse.Dispose(); return; }
    using (menuResponse)
    {
        var menu = await menuResponse.Content.ReadFromJsonAsync<List<MenuItemDto>>() ?? [];
        Console.WriteLine("\nTHỰC ĐƠN");
        foreach (var item in menu)
            Console.WriteLine($"{item.Id}. {item.Name} | {item.Price.ToString("N0", vietnamese)} VND | {(item.IsAvailable ? "Còn món" : "Tạm hết")}");
    }

    Console.Write("Tên khách hàng: ");
    var customerName = Console.ReadLine()?.Trim() ?? string.Empty;
    Console.Write("Số điện thoại: ");
    var customerPhone = Console.ReadLine()?.Trim() ?? string.Empty;
    Console.WriteLine("Nhập mã món và số lượng, ví dụ 1 2. Nhấn Enter trên dòng trống để kết thúc.");

    var items = new List<CreateOrderItemRequest>();
    while (true)
    {
        Console.Write("Món (mã số lượng): ");
        var input = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(input)) break;
        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var menuItemId)
            || !int.TryParse(parts[1], out var quantity))
        {
            Console.WriteLine("Định dạng chưa đúng. Hãy nhập, ví dụ: 1 2");
            continue;
        }
        items.Add(new CreateOrderItemRequest(menuItemId, quantity));
    }

    var request = new CreateOrderRequest(customerName, customerPhone, items);
    using var response = await httpClient.PostAsJsonAsync("/orders", request);
    if (!await EnsureSuccessAsync(response)) return;
    var order = await response.Content.ReadFromJsonAsync<OrderDto>();
    if (order is null) { Console.WriteLine("API không trả thông tin đơn hàng."); return; }
    Console.WriteLine("\nĐặt món thành công.");
    PrintOrder(order);
}

async Task ShowOrdersAsync()
{
    using var response = await httpClient.GetAsync("/orders");
    if (!await EnsureSuccessAsync(response)) return;
    var orders = await response.Content.ReadFromJsonAsync<List<OrderDto>>() ?? [];
    if (orders.Count == 0) { Console.WriteLine("Chưa có đơn hàng."); return; }
    foreach (var order in orders)
        Console.WriteLine($"{order.Id} | {order.CustomerName} | {order.Status} | {order.Total.ToString("N0", vietnamese)} VND | {order.CreatedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}");
}

async Task ShowOrderAsync()
{
    Console.Write("Nhập mã đơn (GUID): ");
    var id = Console.ReadLine()?.Trim();
    if (!Guid.TryParse(id, out var orderId)) { Console.WriteLine("Mã đơn không hợp lệ."); return; }
    using var response = await httpClient.GetAsync($"/orders/{orderId}");
    if (!await EnsureSuccessAsync(response)) return;
    var order = await response.Content.ReadFromJsonAsync<OrderDto>();
    if (order is not null) PrintOrder(order);
}

void PrintOrder(OrderDto order)
{
    Console.WriteLine($"Mã đơn      : {order.Id}");
    Console.WriteLine($"Khách hàng  : {order.CustomerName} ({order.CustomerPhone})");
    Console.WriteLine($"Thời gian   : {order.CreatedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm:ss}");
    Console.WriteLine($"Trạng thái  : {order.Status}");
    foreach (var item in order.Items)
        Console.WriteLine($"  {item.Name} x{item.Quantity} = {item.LineTotal.ToString("N0", vietnamese)} VND");
    Console.WriteLine($"Tổng cộng   : {order.Total.ToString("N0", vietnamese)} VND");
}

static async Task<bool> EnsureSuccessAsync(HttpResponseMessage response)
{
    if (response.IsSuccessStatusCode) return true;
    var error = await response.Content.ReadFromJsonAsync<ApiError>();
    Console.WriteLine($"Yêu cầu thất bại (HTTP {(int)response.StatusCode}): {error?.Code} - {error?.Message}");
    return false;
}
