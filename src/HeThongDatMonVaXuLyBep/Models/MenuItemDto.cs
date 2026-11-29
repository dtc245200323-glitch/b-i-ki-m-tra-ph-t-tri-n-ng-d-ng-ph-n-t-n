namespace HeThongDatMonVaXuLyBep.Models;

public record MenuItemDto(int Id, string Name, string Description,
    string Category, decimal Price, bool IsAvailable);
