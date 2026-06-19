# DbTransferTool

Console app C# `.NET 9` dùng cho bài toán lấy dữ liệu từ SQL Server nguồn, xem dữ liệu mẫu, sau đó mới mở rộng sang bước mapping và insert sang SQL Server đích.

Giai đoạn hiện tại chỉ làm 2 việc:

1. Kiểm tra kết nối thành công tới DB nguồn.
2. Chạy câu `SELECT` để in dữ liệu mẫu ra console.

`TargetDb` hiện chưa dùng, có thể để trống.

## Yêu cầu môi trường

Cần cài `.NET 9 SDK`.

Kiểm tra bằng lệnh:

```bash
dotnet --info
```

Project đã dùng package SQL Server:

```xml
Microsoft.Data.SqlClient
```

## Cấu hình

File cấu hình mặc định là:

```text
appsettings.json
```

File `appsettings.json` chứa thông tin kết nối thật nên không push lên git. Khi clone code về máy mới, tạo file này từ file mẫu:

```powershell
Copy-Item appsettings.example.json appsettings.json
```

Trên Linux:

```bash
cp appsettings.example.json appsettings.json
```

Nội dung mẫu:

```json
{
  "SourceDb": {
    "Provider": "SqlServer",
    "ConnectionString": "Server=SOURCE_HOST;Database=SOURCE_DB;User Id=SOURCE_USER;Password=SOURCE_PASSWORD;TrustServerCertificate=True;",
    "PreviewQuery": "SELECT TOP (10) * FROM YourSourceTable",
    "NetworkCheck": {
      "Enabled": true,
      "Host": "SOURCE_HOST_OR_IP",
      "Port": 1433,
      "TimeoutSeconds": 5
    }
  },
  "TargetDb": {
    "Provider": "",
    "ConnectionString": ""
  }
}
```

Cần sửa 2 phần trong `SourceDb`:

- `ConnectionString`: thông tin kết nối SQL Server nguồn.
- `PreviewQuery`: câu SQL dùng để xem thử dữ liệu.
- `NetworkCheck.Enabled`: bật/tắt kiểm tra ping/port tham khảo.
- `NetworkCheck.Host`: IP hoặc host của SQL Server nguồn.
- `NetworkCheck.Port`: port SQL Server cần kiểm tra.

Ví dụ:

```json
{
  "SourceDb": {
    "Provider": "SqlServer",
    "ConnectionString": "Server=192.168.1.10;Database=HRM;User Id=sa;Password=your_password;TrustServerCertificate=True;",
    "PreviewQuery": "SELECT TOP (10) * FROM Employees",
    "NetworkCheck": {
      "Enabled": true,
      "Host": "192.168.1.10",
      "Port": 1433,
      "TimeoutSeconds": 5
    }
  },
  "TargetDb": {
    "Provider": "",
    "ConnectionString": ""
  }
}
```

Lưu ý: `TargetDb` để trống được trong giai đoạn preview. Khi bắt đầu insert sang DB đích mới cần điền.

## Chạy trên Windows local

Mở PowerShell tại thư mục project:

```powershell
cd C:\Users\CongNC\Downloads\lam_viec_may_cham_cong
```

Restore package:

```powershell
dotnet restore DbTransferTool.csproj
```

Build:

```powershell
dotnet build DbTransferTool.csproj
```

Chạy với `appsettings.json`:

```powershell
dotnet run --project DbTransferTool.csproj
```

Chạy với file config khác, ví dụ `appsettings.Production.json`:

```powershell
dotnet run --project DbTransferTool.csproj -- appsettings.Production.json
```

## Chạy trên Linux production

Sau khi pull code về máy Linux:

```bash
cd /path/to/lam_viec_may_cham_cong
git pull
dotnet restore DbTransferTool.csproj
dotnet build DbTransferTool.csproj
dotnet run --project DbTransferTool.csproj -- appsettings.Production.json
```

Nếu muốn build bản publish:

```bash
dotnet publish DbTransferTool.csproj -c Release -o publish
dotnet publish/DbTransferTool.dll appsettings.Production.json
```

## Kết quả mong đợi

Nếu kết nối DB nguồn thành công, console sẽ in:

```text
[SourceDb] Connection successful.
```

Sau đó app sẽ chạy `PreviewQuery` và in các dòng dữ liệu mẫu.

Nếu lỗi kết nối, app sẽ in thông báo lỗi ra console. Khi đó cần kiểm tra:

- Server SQL Server có truy cập được từ máy đang chạy app không.
- Port SQL Server có mở không, thường là `1433`.
- User/password có đúng không.
- Database name có đúng không.
- SQL Server có cho phép remote connection không.
- Nếu dùng certificate nội bộ, giữ `TrustServerCertificate=True`.

## Kiểm tra mạng thủ công

Nếu app báo lỗi kết nối, có thể tự kiểm tra bằng các lệnh dưới đây.
Các kiểm tra ping/port chỉ mang tính tham khảo. Dù ping hoặc port check thất bại, app vẫn sẽ thử kết nối SQL Server theo `ConnectionString`.

Trên Windows:

```powershell
ping 192.168.1.10
Test-NetConnection 192.168.1.10 -Port 1433
```

Trên Linux:

```bash
ping -c 4 192.168.1.10
nc -vz 192.168.1.10 1433
```

IP và port nên khai báo trong `appsettings.json` tại:

```json
"NetworkCheck": {
  "Enabled": true,
  "Host": "192.168.1.10",
  "Port": 1433,
  "TimeoutSeconds": 5
}
```

Lưu ý: lệnh `ping` chỉ kiểm tra host có phản hồi ICMP không. Kiểm tra SQL Server quan trọng hơn là kiểm tra port bằng `Test-NetConnection` trên Windows hoặc `nc` trên Linux.

Nếu không muốn kiểm tra ping/port, đổi `Enabled` thành `false`:

```json
"NetworkCheck": {
  "Enabled": false,
  "Host": "192.168.1.10",
  "Port": 1433,
  "TimeoutSeconds": 5
}
```

Khi `Enabled=false`, app bỏ qua bước kiểm tra mạng tham khảo và đi thẳng tới bước kết nối SQL Server.

## Luồng xử lý hiện tại

Code hiện chạy theo thứ tự:

1. Đọc file config.
2. Validate `SourceDb`.
3. Kiểm tra mạng tham khảo tới `NetworkCheck.Host` và `NetworkCheck.Port`.
4. Mở kết nối SQL Server nguồn.
5. Thông báo kết nối thành công.
6. Chạy `PreviewQuery`.
7. In dữ liệu mẫu ra console.
8. Dừng lại, chưa insert sang DB đích.

## Cấu trúc code

- `Program.cs`: điểm vào của console app.
- `Configuration/`: đọc và validate cấu hình.
- `Database/DbConnectionFactory.cs`: tạo SQL connection theo provider.
- `Database/DbConnectionTester.cs`: test kết nối DB.
- `Repositories/SourceRepository.cs`: đọc dữ liệu nguồn.
- `Repositories/TargetRepository.cs`: để sẵn cho bước insert sau này.
- `Services/TransferPreviewService.cs`: điều phối luồng preview.

## Việc cần chốt trước khi insert

1. Query nguồn chính thức.
2. Danh sách bảng/cột nguồn cần lấy.
3. Danh sách bảng/cột đích cần ghi.
4. Rule mapping nghiệp vụ giữa nguồn và đích.
5. Cách xử lý dữ liệu trùng: bỏ qua, cập nhật, upsert, hay báo lỗi.
6. Cách chạy insert: chạy một lần, chạy theo lịch, hay chạy định kỳ.
7. Batch size khi insert dữ liệu lớn.
8. Có dùng transaction không.
9. Cần log lỗi ra console, file, hay bảng log trong DB.

## Ghi chú bảo mật

Không nên commit file chứa password production thật lên git.

Nên tạo file riêng như:

```text
appsettings.Production.json
```

File này đã được đưa vào `.gitignore`, dùng để chứa connection string thật trên máy production.
