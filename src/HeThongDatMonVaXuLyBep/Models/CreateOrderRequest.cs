namespace HeThongDatMonVaXuLyBep.Models;

public record CreateOrderRequest(
    string? CustomerName,
    string? CustomerPhone,
    List<CreateOrderItemRequest>? Items);

public record CreateOrderItemRequest(int MenuItemId, int Quantity);
