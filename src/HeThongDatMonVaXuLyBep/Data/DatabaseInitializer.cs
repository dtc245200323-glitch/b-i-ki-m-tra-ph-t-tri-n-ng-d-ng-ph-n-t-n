using HeThongDatMonVaXuLyBep.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongDatMonVaXuLyBep.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(OrderingDbContext database)
    {
        // Tạo schema khi chưa có database; không xóa hay ghi đè dữ liệu cũ.
        // Khi đổi schema ở tuần sau, chuyển sang EF Core migrations.
        var created = await database.Database.EnsureCreatedAsync();
        if (!created) return;
        database.MenuItems.AddRange(
            new MenuItem { Name = "Phở bò", Description = "Phở nước dùng bò, thịt bò và rau thơm.", Category = "Món chính", Price = 55000m },
            new MenuItem { Name = "Cơm gà", Description = "Cơm ăn kèm gà, dưa leo và nước chấm.", Category = "Món chính", Price = 45000m },
            new MenuItem { Name = "Bún chả", Description = "Bún ăn kèm chả nướng, rau sống và nước chấm.", Category = "Món chính", Price = 50000m },
            new MenuItem { Name = "Gỏi cuốn", Description = "Một phần gồm hai cuốn tôm thịt và nước chấm.", Category = "Món khai vị", Price = 30000m },
            new MenuItem { Name = "Trà đào", Description = "Trà đào dùng lạnh, có miếng đào.", Category = "Đồ uống", Price = 25000m },
            new MenuItem { Name = "Nước cam", Description = "Nước cam vắt tươi.", Category = "Đồ uống", Price = 30000m });
        await database.SaveChangesAsync();
    }
}
