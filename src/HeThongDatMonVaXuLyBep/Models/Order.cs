namespace HeThongDatMonVaXuLyBep.Models;

public enum OrderStatus { Pending, Preparing, Ready, Cancelled }

/// <summary>Thông tin khách lưu cùng đơn; chưa cần tài khoản đăng nhập.</summary>
public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public List<OrderItem> Items { get; set; } = [];
}
