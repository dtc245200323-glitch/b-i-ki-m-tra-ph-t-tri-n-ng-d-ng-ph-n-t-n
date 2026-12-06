namespace HeThongDatMonVaXuLyBep.Models;

public record OrderDto(
    Guid Id,
    string CustomerName,
    string CustomerPhone,
    DateTime CreatedAtUtc,
    string Status,
    decimal Total,
    IReadOnlyList<OrderLineDto> Items);

public record OrderLineDto(
    int MenuItemId,
    string Name,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
