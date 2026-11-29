namespace HeThongDatMonVaXuLyBep.Models;

/// <summary>Món ăn lưu trong database. Giá tính bằng VND.</summary>
public class MenuItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
}
