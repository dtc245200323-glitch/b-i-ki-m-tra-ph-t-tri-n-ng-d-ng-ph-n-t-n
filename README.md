# Hệ thống đặt món và xử lý tại bếp

## Tuần 1 đã triển khai

- ASP.NET Core Web API và Console Client chạy ở hai tiến trình riêng.
- SQLite lưu trên đĩa, truy cập bằng Entity Framework Core.
- Ba bảng: `MenuItems`, `Orders`, `OrderItems`; có khóa ngoại và ràng buộc giá/số lượng dương.
- Lưu thông tin khách trực tiếp trong đơn; trạng thái gồm Pending, Preparing, Ready, Cancelled.
- Tạo 6 món mẫu khi database được khởi tạo lần đầu. Khởi động lại không ghi đè dữ liệu.
- `GET /menu` đọc database, trả JSON qua DTO. Client hiển thị tiếng Việt, giá VND và xử lý lỗi kết nối.

## Chạy bài

Cần .NET SDK 10. Tại thư mục gốc solution:

```powershell
dotnet restore HeThongDatMonVaXuLyBep.slnx
dotnet build HeThongDatMonVaXuLyBep.slnx --no-restore
dotnet run --project src/HeThongDatMonVaXuLyBep --launch-profile http
```

Mở terminal thứ hai tại thư mục gốc:

```powershell
dotnet run --project src/HeThongDatMonVaXuLyBep.Client -- http://localhost:5081
```

Có thể mở `http://localhost:5081/menu` để xem JSON hoặc dùng file `.http` trong project API.
Console là giao diện tuần 1; chưa có giao diện web.

## Tuần 2: đặt món và tra cứu đơn

API:

- `GET /menu`: xem món.
- `POST /orders`: tạo đơn với `customerName`, `customerPhone` và mảng `items` gồm `menuItemId`, `quantity`.
- `GET /orders`: danh sách đơn mới nhất trước.
- `GET /orders/{id}`: chi tiết đơn theo GUID.

Ví dụ tạo đơn:

```json
{
  "customerName": "Nguyen Van A",
  "customerPhone": "0901234567",
  "items": [
    { "menuItemId": 1, "quantity": 2 },
    { "menuItemId": 5, "quantity": 1 }
  ]
}
```

API kiểm tra tên/số điện thoại, số lượng, mã món và tình trạng còn món. Dòng trùng món được gộp; tên và giá tại lúc đặt được chụp vào chi tiết đơn. Đơn mới bắt đầu ở `Pending`; tổng tiền được tính từ các dòng chi tiết.
Client có các chức năng xem thực đơn, đặt món, xem danh sách và xem chi tiết đơn.

## Database và mô hình dữ liệu

File mặc định: `src/HeThongDatMonVaXuLyBep/data/ordering.db`, được tạo tự động khi API chạy lần đầu.
Thư mục data bị bỏ qua bởi Git. Dừng API rồi chạy lại vẫn dùng file cũ.
Đường dẫn tương đối trong connection string được tính từ thư mục project API.
Có thể thay cấu hình `ConnectionStrings:OrderingDatabase` trong appsettings.json hoặc biến môi trường `ConnectionStrings__OrderingDatabase`.

- MenuItems: Id, Name, Description, Category, Price (decimal, VND), IsAvailable.
- Orders: Id (Guid), CustomerName, CustomerPhone, CreatedAtUtc, Status.
- OrderItems: Id, OrderId, MenuItemId, MenuItemName, UnitPrice, Quantity.
- Một đơn có nhiều chi tiết; mỗi chi tiết tham chiếu một món. Tên và giá tại lúc đặt được lưu riêng để giữ lịch sử.
- Xóa đơn sẽ xóa chi tiết; không cho xóa món đang được chi tiết đơn tham chiếu.

Tuần 1 dùng EnsureCreated để khởi tạo schema, chưa dùng migrations. Cơ chế này không tự cập nhật schema database cũ.
Trước khi thay đổi schema ở tuần sau cần chuyển sang migrations và xử lý dữ liệu cũ; không xóa database có dữ liệu cần giữ.
Provider EF Core SQLite 10.0.0; SQLitePCLRaw bundle 3.0.5 dùng SQLite native mới hơn.
NuGet.Config dùng nguồn nuget.org và lưu package trong .nuget/packages của workspace.
API phục vụ HTTP cục bộ ở cổng 5081. Console logging được giữ; Windows Event Log được tắt để không cần quyền ghi system log.

## Phạm vi các tuần tiếp theo

- Tuần 3: RabbitMQ, Kitchen Worker.
- Tuần 4: sự kiện, Notification Service, SignalR.
- Tuần 5: hủy đơn và xử lý lỗi.
- Tuần 6: Docker Compose, kiểm thử và báo cáo.

Hai báo cáo SUPPORTLY cũ trong output thuộc đề tài trước, không dùng làm bài nộp cho đề tài này.
