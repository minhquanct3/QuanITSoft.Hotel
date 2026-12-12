# PROJECT CONTEXT – QUANITSOFT HOTEL

## 1. Thông tin chung

- **Tên dự án:** QuanITSoft Hotel
- **Đơn vị phát triển:** QuanITSoft
- **Mục tiêu:** Xây dựng phần mềm quản lý khách sạn, nhà nghỉ (quản lý phòng, khách lưu trú, dịch vụ và tính tiền phòng).
- **Đối tượng sử dụng:** Khách sạn, nhà nghỉ quy mô nhỏ và vừa.
- **Người phát triển:** Một lập trình viên phát triển độc lập, đồng thời vẫn làm công việc IT toàn thời gian tại công ty.

## 2. Định hướng phát triển

Dự án được phát triển theo hướng dài hạn, từng bước một.

**Nguyên tắc:**
- Không đặt áp lực phải thành công nhanh hoặc phải có doanh số.
- Ưu tiên sản phẩm hoạt động ổn định, dễ sử dụng và dễ bảo trì.
- Không xây dựng kiến trúc quá phức tạp.
- Không sử dụng Microservices.
- Không over-engineering.
- Tập trung hoàn thành từng chức năng thực tế.
- Tái sử dụng các thành phần chung khi có nhu cầu thực tế.

Người phát triển hiện có 2 dự án phần mềm đang được khách hàng sử dụng. Dự định nâng cấp miễn phí cho khách hàng hiện tại nhằm duy trì mối quan hệ và thử nghiệm công nghệ, sản phẩm mới.

## 3. Công nghệ đã thống nhất

### Desktop Application

| Thành phần | Công nghệ |
|---|---|
| Framework hiện tại | `.NET 9` (`net9.0`) |
| Framework mục tiêu | `.NET 10` (trong tương lai, chỉ nâng khi có yêu cầu) |
| UI | WPF |
| Architecture | MVVM |
| MVVM Toolkit | `CommunityToolkit.Mvvm` |
| Database | SQLite |
| Data Access | `Dapper` |
| SQLite Provider | `Microsoft.Data.Sqlite` |
| Dependency Injection | `Microsoft.Extensions.DependencyInjection` |
| Logging | `Serilog` |
| IDE | Antigravity IDE |
| Source Control | Git + GitHub |

### Các nguyên tắc kỹ thuật bắt buộc

- Sử dụng **Dapper**, **KHÔNG** sử dụng Entity Framework hoặc EF Core.
- Database Desktop sử dụng **SQLite** (không sử dụng SQL Server cho phiên bản Desktop).
- Viết code dễ hiểu, dễ bảo trì, phù hợp với dự án do một người phát triển.
- Sử dụng `async/await` và `CancellationToken` khi phù hợp.
- Luôn sử dụng **SQL Parameter** để tránh SQL Injection.
- Tách biệt **Business Logic** và **Data Access**.
- Sử dụng Dependency Injection cho các thành phần cần thiết.
- Không tạo quá nhiều Interface, Generic Repository hoặc các tầng abstraction không cần thiết.
- Với các gói `Microsoft.*`, **luôn cài phiên bản nhánh `9.0.x`** tương thích `.NET 9` (tránh cài mặc định bản `10.x`/`11.x` gây cảnh báo không tương thích với `net9.0`).

## 4. Chiến lược Database & Định hướng mở rộng Web

- Phiên bản **Desktop** sử dụng **SQLite** (file cục bộ `QuanITSoft.Hotel.db`, bật `PRAGMA foreign_keys = ON` và `PRAGMA journal_mode = WAL`).
- Thiết kế **Core** và **Application** (Business Logic) độc lập hoàn toàn với Database Provider để có thể tái sử dụng khi phát triển phiên bản **Web (PostgreSQL)** trong tương lai.
- Do cú pháp SQL giữa SQLite và PostgreSQL có khác biệt, tầng `Infrastructure` có thể tách Repository theo từng Database Provider khi thực sự phát triển bản Web.

## 5. Đường dẫn dự án

- **Thư mục gốc:** `D:\PHAN MEM - WEB\QuanITSoft`
- **Thư mục dự án:** `D:\PHAN MEM - WEB\QuanITSoft\QuanITSoft.Hotel`

## 6. Cấu trúc Solution & Thư mục

```text
QuanITSoft.Hotel/
│
├── src/
│   ├── QuanITSoft.Hotel.Core/           # Entity, Enum, Business Rules
│   ├── QuanITSoft.Hotel.Application/    # DTO, Service, Interface, Use Cases
│   ├── QuanITSoft.Hotel.Infrastructure/ # SQLite, Dapper, Data, Repositories
│   ├── QuanITSoft.Hotel.Shared/         # Helper, Constants dùng chung
│   └── QuanITSoft.Hotel.Desktop/        # (Step 5) WPF UI & Composition Root
│
├── tools/                               # Công cụ kiểm tra / tiện ích nội bộ (nếu cần)
├── PROJECT_CONTEXT.md
└── QuanITSoft.Hotel.sln
```

### Trách nhiệm & Chiều phụ thuộc

| Project | Trách nhiệm | Tham chiếu |
|---|---|---|
| `Core` | Entity, Enum, Business Rules | Không phụ thuộc project nào |
| `Application` | DTO, Service, Interface, Use Cases | `Core` |
| `Infrastructure` | SQLite, Dapper, Connection Factory, Initializer, Repository | `Core`, `Application` |
| `Shared` | Helper, Constants và thành phần dùng chung | Độc lập (chỉ dùng khi thật sự cần) |
| `Desktop` *(Step 5)* | WPF UI, ViewModel, Composition Root (DI) | `Core`, `Application`, `Infrastructure` |

```text
Core
  ↑
Application
  ↑
Infrastructure
  ↑
Desktop (Composition Root)
```

Việc đặt các Project bên trong thư mục `src/` là chuẩn và được giữ nguyên.

### Danh sách NuGet Packages đang sử dụng

| Project | Package | Phiên bản hiện tại | Ghi chú |
|---|---|---|---|
| `Application` | `Microsoft.Extensions.DependencyInjection.Abstractions` | `9.0.8` | Đăng ký DI mở rộng ở tầng Application |
| `Infrastructure` | `Dapper` | `2.1.100` | Micro-ORM truy vấn SQLite |
| `Infrastructure` | `Microsoft.Data.Sqlite` | `9.0.8` | SQLite ADO.NET Provider |
| `Desktop` | `CommunityToolkit.Mvvm` | `8.4.0` | Hỗ trợ MVVM (`ObservableObject`, `RelayCommand`) |
| `Desktop` | `Microsoft.Extensions.DependencyInjection` | `9.0.8` | DI Container tại Composition Root |
| `Desktop` | `Serilog` | `4.2.0` | Logging có cấu trúc |
| `Desktop` | `Serilog.Sinks.File` | `6.0.0` | Ghi log theo ngày vào thư mục `Logs/` |

*(Chỉ bổ sung package mới khi thực sự cần thiết cho từng chức năng.)*

## 7. Trạng thái công việc hiện tại

### Đã hoàn thành

- [x] Tạo thư mục dự án và Solution `QuanITSoft.Hotel.sln`.
- [x] Tạo 4 Class Library trong `src/` với Target Framework `net9.0` (`Nullable=enable`, `ImplicitUsings=enable`).
- [x] Thêm các Project vào Solution và thiết lập Project Reference.
- [x] Chuẩn hóa NuGet tương thích `.NET 9`: `Microsoft.Extensions.DependencyInjection.Abstractions` (`9.0.8`), `Dapper` (`2.1.100`), `Microsoft.Data.Sqlite` (`9.0.8`).
- [x] **Step 3 – Database Foundation:**
  - [x] Tạo thư mục `Data` trong `QuanITSoft.Hotel.Infrastructure` (và xóa `Class1.cs` mẫu).
  - [x] Tạo `DatabaseOptions.cs` (cấu hình đường dẫn mặc định `Data/QuanITSoft.Hotel.db` và Connection String).
  - [x] Tạo `IDbConnectionFactory.cs` và `SqliteConnectionFactory.cs`.
  - [x] Tạo `DatabaseInitializer.cs` (bật `WAL`, `foreign_keys`, tạo bảng `AppMetadata` và dữ liệu khởi tạo).
  - [x] Tạo công cụ kiểm tra `tools/QuanITSoft.Hotel.DbCheck` và xác nhận kết nối SQLite (`3.46.1`) + Dapper hoạt động thành công, build sạch `0 Error(s), 0 Warning(s)`.
- [x] **Step 4 – Dependency Injection:**
  - [x] Tạo `DependencyInjection.cs` (`AddApplication`) trong `QuanITSoft.Hotel.Application` (và xóa `Class1.cs` mẫu).
  - [x] Tạo `DependencyInjection.cs` (`AddInfrastructure`) trong `QuanITSoft.Hotel.Infrastructure` (đăng ký `DatabaseOptions`, `IDbConnectionFactory`, `DatabaseInitializer` và sẵn khung cho Repository).
  - [x] Cập nhật `tools/QuanITSoft.Hotel.DbCheck` kiểm tra resolve DI end-to-end với `ValidateScopes = true`, `ValidateOnBuild = true` — chạy thành công, build sạch `0 Error(s), 0 Warning(s)`.
- [x] **Step 5 – WPF Desktop:**
  - [x] Tạo project `QuanITSoft.Hotel.Desktop` (`net9.0-windows`, WPF) và thêm vào `QuanITSoft.Hotel.sln` trong thư mục `src`.
  - [x] Cài đặt `CommunityToolkit.Mvvm` (`8.4.0`), `Microsoft.Extensions.DependencyInjection` (`9.0.8`), `Serilog` (`4.2.0`), `Serilog.Sinks.File` (`6.0.0`).
  - [x] Cấu hình Composition Root, DI (`ValidateScopes`, `ValidateOnBuild`), Serilog (`Logs/hotel-.log`) và khởi tạo SQLite khi khởi động trong `App.xaml.cs`.
  - [x] Xây dựng `ViewModels/MainViewModel.cs` và khung giao diện chính `Views/MainWindow.xaml` (Sidebar điều hướng, kiểm tra kết nối SQLite trực tiếp).
  - [x] Build toàn bộ Solution (5 project) thành công với `0 Error(s), 0 Warning(s)`.

- [x] **Step 6 – Git & GitHub:**
  - [x] Tạo `.gitignore` (chuẩn `.NET`, loại trừ `bin/`, `obj/`, `*.db`, `Logs/`).
  - [x] Tạo `README.md`.
  - [x] Khởi tạo Git Repository (`main`), commit và push thành công lên GitHub Private Repository (`https://github.com/minhquanct3/QuanITSoft.Hotel.git`).

### Chưa thực hiện *(Giai đoạn 2 – Chức năng nghiệp vụ cốt lõi)*

- [ ] **Step 7 – Thiết kế CSDL & Quản lý Loại phòng (`RoomType`) / Danh mục Phòng (`Room`).**
- [ ] **Step 8 – Sơ đồ phòng trực quan & Nghiệp vụ Nhận phòng (`Check-in`) / Trả phòng (`Check-out`).**
- [ ] **Step 9 – Quản lý Dịch vụ / Phụ thu & Tính tiền phòng, Hóa đơn.**
- [ ] **Step 10 – Thống kê doanh thu cơ bản & Sao lưu / Phục hồi dữ liệu SQLite.**

## 8. Lộ trình công việc tiếp theo

### Giai đoạn 1 – Nền tảng kỹ thuật *(Đã hoàn thành 100%)*

- **Step 3 – Database Foundation:** Đã hoàn tất tầng nền tảng SQLite + Dapper trong `QuanITSoft.Hotel.Infrastructure/Data`.
- **Step 4 – Dependency Injection:** Đã tạo `AddApplication()` và `AddInfrastructure()`.
- **Step 5 – WPF Desktop:** Đã tạo `QuanITSoft.Hotel.Desktop`, cấu hình MVVM, DI, Serilog và khung giao diện chính `MainWindow`.
- **Step 6 – Git & GitHub:** Đã khởi tạo Git, `.gitignore`, `README.md` và push nhánh `main` lên GitHub Private Repository.

### Giai đoạn 2 – Phát triển nghiệp vụ cốt lõi (triển khai từng bước)

1. **Step 7 – Quản lý Loại phòng & Phòng:** Thiết kế Entity (`Core`), bảng SQLite (`RoomTypes`, `Rooms`), Repository Dapper (`Infrastructure`), Service/DTO (`Application`) và màn hình CRUD trên WPF (`Desktop`).
2. **Step 8 – Sơ đồ phòng & Nhận/Trả phòng:** Hiển thị danh sách phòng theo trạng thái (Trống / Đang ở / Đang dọn / Bảo trì), thao tác nhận phòng theo giờ hoặc qua đêm/ngày.
3. **Step 9 – Dịch vụ & Tính tiền phòng:** Thêm dịch vụ (nước, đồ ăn, phụ thu), công thức tính tiền giờ/ngày linh hoạt và lưu lịch sử hóa đơn.
4. **Step 10 – Báo cáo & Sao lưu:** Báo cáo doanh thu theo ngày/tháng, sao lưu/phục hồi file `QuanITSoft.Hotel.db`.

## 9. Yêu cầu đối với AI Agent hỗ trợ dự án

Khi hỗ trợ phát triển QuanITSoft Hotel, cần tuân thủ:

1. Trả lời bằng tiếng Việt.
2. Hướng dẫn từng bước, không triển khai quá nhiều việc cùng lúc.
3. Khi đưa code, cung cấp đầy đủ tên **Project**, tên **Folder** và tên **File**.
4. Ưu tiên code thực tế, gọn gàng, có thể sử dụng trực tiếp.
5. Sử dụng **Dapper**, tuyệt đối **không** sử dụng EF Core.
6. Không tự ý thay đổi kiến trúc đã thống nhất.
7. Không tự ý nâng cấp `.NET 9` lên `.NET 10` khi chưa có yêu cầu.
8. Không thêm package nếu chưa thực sự cần thiết.
9. Luôn kiểm tra khả năng tương thích của NuGet Package với `.NET 9` (build không cảnh báo TFM).
10. Mỗi bước cần có hướng dẫn kiểm tra kết quả trước khi chuyển sang bước tiếp theo.
11. Tránh xây dựng kiến trúc phức tạp vì dự án do một người phát triển và bảo trì.
12. Cập nhật tiến độ trong `PROJECT_CONTEXT.md` sau khi hoàn thành mỗi bước lớn.

**Mục tiêu quan trọng nhất: Xây dựng QuanITSoft Hotel thành một sản phẩm thực tế, ổn định, dễ bảo trì và có thể phát triển lâu dài.**
