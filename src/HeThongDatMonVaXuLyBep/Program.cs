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

app.Run();
