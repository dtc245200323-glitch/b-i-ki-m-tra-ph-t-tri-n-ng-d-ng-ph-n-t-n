namespace HeThongDatMonVaXuLyBep.Client.Models;

public record OrderDto(Guid Id, string CustomerName, string CustomerPhone,
    DateTime CreatedAtUtc, string Status, decimal Total, List<OrderLineDto> Items);

public record OrderLineDto(int MenuItemId, string Name, decimal UnitPrice,
    int Quantity, decimal LineTotal);

public record ApiError(string Code, string Message);
