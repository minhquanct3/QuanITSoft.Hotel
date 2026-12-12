# QuanITSoft Hotel

Phần mềm quản lý khách sạn, nhà nghỉ quy mô nhỏ và vừa (quản lý phòng, khách lưu trú, dịch vụ và tính tiền phòng), phát triển bởi **QuanITSoft**.

## Công nghệ sử dụng

- **Framework:** `.NET 9` (`net9.0` / `net9.0-windows`)
- **Desktop UI:** WPF + MVVM (`CommunityToolkit.Mvvm`)
- **Database:** SQLite (`Microsoft.Data.Sqlite`)
- **Data Access:** Dapper *(không sử dụng EF Core)*
- **Dependency Injection:** `Microsoft.Extensions.DependencyInjection`
- **Logging:** Serilog (`Serilog.Sinks.File`)

## Cấu trúc Solution

```text
QuanITSoft.Hotel/
├── src/
│   ├── QuanITSoft.Hotel.Core/           # Entity, Enum, Business Rules
│   ├── QuanITSoft.Hotel.Application/    # DTO, Service, Interface, Use Cases, DI
│   ├── QuanITSoft.Hotel.Infrastructure/ # SQLite, Dapper, Data, Repositories, DI
│   ├── QuanITSoft.Hotel.Shared/         # Helper, Constants dùng chung
│   └── QuanITSoft.Hotel.Desktop/        # WPF UI, ViewModels, Composition Root
├── tools/
│   └── QuanITSoft.Hotel.DbCheck/        # Công cụ kiểm tra nhanh DI + SQLite + Dapper
├── PROJECT_CONTEXT.md                   # Tài liệu ngữ cảnh & lộ trình phát triển
└── QuanITSoft.Hotel.sln
```

## Hướng dẫn build & chạy

Yêu cầu môi trường: Windows + **.NET 9 SDK**.

```powershell
# Khôi phục gói và build toàn bộ Solution
dotnet build QuanITSoft.Hotel.sln

# Chạy ứng dụng WPF Desktop
dotnet run --project src\QuanITSoft.Hotel.Desktop\QuanITSoft.Hotel.Desktop.csproj

# (Tùy chọn) Kiểm tra nhanh DI + SQLite + Dapper qua Console
dotnet run --project tools\QuanITSoft.Hotel.DbCheck\QuanITSoft.Hotel.DbCheck.csproj
```

Khi khởi chạy, ứng dụng tự động tạo:
- Cơ sở dữ liệu SQLite tại `Data/QuanITSoft.Hotel.db` (bật `WAL` và `foreign_keys`).
- File log hằng ngày tại `Logs/hotel-YYYYMMDD.log`.

## Tài liệu dự án

Xem chi tiết kiến trúc, nguyên tắc phát triển và lộ trình tại [PROJECT_CONTEXT.md](PROJECT_CONTEXT.md).
