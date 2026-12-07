# MysteryBoxStore.Vulnerable

## Mục đích và cảnh báo

Đây là phiên bản cố ý giữ một số cấu hình và xử lý yếu để phục vụ thực hành an toàn thông tin trong môi trường localhost, với dữ liệu giả. Không dùng tài khoản, mật khẩu hoặc dữ liệu cá nhân thật. Không triển khai công khai, không mở cổng ra Internet và không kết nối tới hệ thống ngoài phạm vi phòng lab.

## Trạng thái baseline bảo mật

Các mục dưới đây được xác nhận trong source hiện tại:

| Hạng mục | Vị trí | Trạng thái |
|---|---|---|
| Mật khẩu lưu dạng plaintext và so sánh trực tiếp khi đăng nhập | `Models/User.cs`, `Data/MysteryBoxDbContext.cs`, `Controllers/AccountController.cs` | Có chủ đích trong bản Vulnerable; chỉ dùng tài khoản giả |
| Không có giới hạn tốc độ hoặc khóa tài khoản sau đăng nhập sai | `Controllers/AccountController.cs`, `Program.cs` | Không thấy rate limiter hoặc lockout |
| Cookie xác thực thiếu các thuộc tính bảo vệ | `Program.cs` | `HttpOnly=false`, `SameSite=None`; `SecurePolicy=Always` chỉ trong Development để Chrome chấp nhận cookie trên localhost, các môi trường khác vẫn `None` |
| POST không có antiforgery protection | Các form POST trong `Views/Account/`, `Views/Cart/`, `Views/Checkout/`, `Views/Profile/`, `Views/Admin/`, `Views/Product/` | Các form liên quan tắt antiforgery; chỉ kiểm thử trên localhost và tài khoản giả |
| Quản lý phiên | `Program.cs` | Ứng dụng dùng cookie authentication, không đăng ký ASP.NET Core Session. Cookie có thời hạn 4 giờ và trạng thái tài khoản không được kiểm tra lại trên mỗi request sau khi đăng nhập |
| HTTP | `Program.cs` | Có thể chạy cục bộ bằng HTTP-only binding bên dưới. Không truy cập từ máy khác hoặc triển khai công khai |

### Những nội dung chưa được xác nhận là mô phỏng

- Chưa xác nhận có điểm kiểm thử SQL Injection được thiết kế trong ứng dụng; không có lời gọi raw SQL được tìm thấy trong source C#.
- Chưa xác nhận có điểm kiểm thử XSS được thiết kế; không tìm thấy `Html.Raw` trong các Razor view.
- Chưa có Security Lab riêng hoặc cơ sở dữ liệu Security Lab được cấu hình.

Không trình bày các mục trên như lỗ hổng đã được mô phỏng cho đến khi có route kiểm thử rõ ràng và được phê duyệt riêng. Không bổ sung điểm yếu mới vào các luồng cửa hàng ngoài phạm vi đã thống nhất.

## Chạy cục bộ

Yêu cầu .NET 10 SDK và SQL Server theo cấu hình hiện có của dự án. Không thay đổi connection string trong quá trình chạy.

Mở PowerShell tại thư mục `MysteryBoxStore.Vulnerable`:

```powershell
dotnet restore
dotnet build --configuration Release
dotnet run --configuration Release --no-build --no-launch-profile --project .\MysteryBoxStore.Vulnerable.csproj --urls http://localhost:5042
```

Sau đó mở `http://localhost:5042`. Chỉ bind vào `localhost`; dừng ứng dụng bằng `Ctrl+C`.

### Lưu ý database

Trong môi trường hiện tại, migration `20261207044510_AddUserAccountStatusAndSoftDelete` đã được áp dụng sau khi được cho phép. Migration chỉ bổ sung cờ trạng thái tài khoản; không xóa bảng hoặc dữ liệu hiện có.

Kiểm thử POST dùng database riêng `MysteryBoxStore_Vulnerable_Test` với dữ liệu giả. Website thử nghiệm được chạy với `ConnectionStrings__DefaultConnection` override riêng cho tiến trình; `appsettings.json` của cửa hàng không bị thay đổi. Không dùng dữ liệu thật và không tự chạy migration, seeder hoặc thao tác ghi database khác.

## Phạm vi cửa hàng

Checkout chỉ tạo đơn minh họa; không tích hợp thanh toán hoặc vận chuyển thật. Các luồng ghi database cần được kiểm thử trên database thử nghiệm đã được cho phép, không dùng dữ liệu thật.
