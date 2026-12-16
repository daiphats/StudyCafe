# Study Café

Ứng dụng quản lý quán cà phê học bài (study café) dành cho nhân viên và chủ quán: đăng nhập theo ca, xem tình trạng chỗ ngồi và phòng nhóm, đặt chỗ trước, check-in khách và gọi món. Ứng dụng viết bằng .NET MAUI (C#), dữ liệu lưu trên SQL Server, giao diện song ngữ Anh và Việt.

## Mục lục

1. [Tính năng](#tính-năng)
2. [Ảnh màn hình và cách dùng](#ảnh-màn-hình-và-cách-dùng)
3. [Công nghệ sử dụng](#công-nghệ-sử-dụng)
4. [Yêu cầu cài đặt](#yêu-cầu-cài-đặt)
5. [Cài đặt và chạy](#cài-đặt-và-chạy)
6. [Tài khoản dùng thử](#tài-khoản-dùng-thử)
7. [Quy tắc nghiệp vụ](#quy-tắc-nghiệp-vụ)
8. [Cơ sở dữ liệu](#cơ-sở-dữ-liệu)
9. [Cấu trúc thư mục](#cấu-trúc-thư-mục)
10. [Kiểm thử](#kiểm-thử)
11. [Lỗi thường gặp](#lỗi-thường-gặp)
12. [Hướng phát triển](#hướng-phát-triển)
13. [Lưu ý bảo mật](#lưu-ý-bảo-mật)

## Tính năng

**Đã có**

- Đăng nhập cho nhân viên và chủ quán. Mật khẩu lưu dạng băm PBKDF2, không lưu mật khẩu gốc. Vai trò lấy theo tài khoản: chủ quán thấy thêm doanh thu và các mục quản lý.
- Trang Tổng quan: sơ đồ 30 chỗ ngồi chung và 3 phòng nhóm theo thời gian thực, phiên đang mở, nhắc nhở, doanh thu tuần (chỉ chủ quán), món bán chạy trong ngày.
- Đặt chỗ trước cho chỗ ngồi hoặc phòng nhóm: chọn ngày, giờ bắt đầu, giờ kết thúc, bấm chọn chỗ trên sơ đồ; đổi lịch, hủy lịch, check-in từ lịch đặt. Hệ thống chặn trùng giờ và quá sức chứa.
- Check-in khách đến thẳng (khách thành viên hoặc khách vãng lai).
- Gọi món cho chỗ đang có khách: chọn món theo loại, số lượng, ghi chú; món được cộng vào hóa đơn đang mở của phiên.
- Tìm khách theo số điện thoại: khách cũ hiện tên, khách mới tự tạo khi lưu.
- Đổi ngôn ngữ Anh / Việt ở mọi trang.

**Mới trong bản UPD1.1**

- Check-out & thanh toán: xem hóa đơn tạm tính (tiền chỗ + tiền món, tự trừ giờ gói thành viên), chọn tiền mặt / chuyển khoản / thẻ, tính tiền thối, chủ quán nhập được giảm giá; lưu phiếu thanh toán ra file `.txt`. Mở từ nút "Check-out & thanh toán", nút "Check-out" ở bảng Phiên đang mở, hoặc bấm vào chỗ đang có khách.
- Đặt chỗ: chọn giờ kết thúc theo bước 30 phút; giờ mở cửa đọc từ bảng `CaLam`; đặt trước tối đa 14 ngày; phòng nhóm tự chọn sẵn phòng nhỏ nhất vừa đủ và cảnh báo khi nhóm nhỏ giữ phòng lớn.
- Lịch quá 15 phút giữ chỗ mà khách chưa đến tự chuyển thành "Không đến" và trả chỗ cho người khác.
- Check-in lịch đặt khi chỗ đó vẫn còn người ngồi: chọn chuyển khách sang một chỗ trống khác cùng loại.
- Một khách (cùng SĐT) không giữ được hai chỗ trùng giờ; đổi lịch không đổi được sang khách khác.
- Check-in khách vãng lai vào chỗ có lịch đặt sau trong ngày thì app nhắc giờ phải trả chỗ; thẻ Nhắc nhở báo khi chỗ sắp có khách đặt mà người cũ chưa về.
- Hộp thoại lỗi đăng nhập là hộp thoại khóa: form đăng nhập giữ nguyên phía sau, nút X của cửa sổ và Alt+F4 không có tác dụng cho tới khi bấm OK.

**Chưa có** (đánh dấu `TODO [...]` trong code, xem [Hướng phát triển](#hướng-phát-triển))

- In hóa đơn trực tiếp ra máy in (hiện lưu thành file .txt rồi in bằng Notepad).
- Bán gói thành viên, quản lý khách, thực đơn, nhân viên và ca, thống kê.

## Ảnh màn hình và cách dùng

### 1. Đăng nhập

![Màn hình đăng nhập](image_demo/login.png)

- Mở ứng dụng sẽ thấy form đăng nhập. Cửa sổ lúc này nhỏ, nằm giữa màn hình và không kéo giãn hay phóng to được.
- Nhập tên đăng nhập và mật khẩu (xem [Tài khoản dùng thử](#tài-khoản-dùng-thử)). Bấm biểu tượng con mắt để hiện hoặc ẩn mật khẩu.
- Nhập sai hoặc không kết nối được cơ sở dữ liệu thì một hộp thoại báo lỗi hiện ra, phải bấm OK mới đóng.
- Trang Tổng quan được tạo sẵn bên dưới form. Đăng nhập đúng thì form ẩn đi và cửa sổ mở to; bấm "Đăng xuất" thì form hiện lại. Khi chưa đăng nhập, trang bên dưới không đọc dữ liệu.
- Nút EN / VI dùng để đổi ngôn ngữ ngay tại màn hình đăng nhập.

### 2. Tổng quan

![Trang tổng quan](image_demo/tongquan.png)

- Thanh trên cùng: menu các trang, đổi ngôn ngữ, thông báo, tên và ca của người đang đăng nhập, nút đăng xuất. Các mục Thực đơn, Thống kê, Nhân viên và ca chỉ chủ quán thấy.
- Thao tác nhanh: Check-in, Order, Đặt chỗ trước, Đặt phòng nhóm, Hủy / đổi lịch. Các nút còn lại đang phát triển.
- Thẻ chào: số chỗ Đang dùng, Trống, Đã đặt; doanh thu hôm nay nếu là chủ quán.
- Sơ đồ chỗ và phòng: xanh là đang dùng, trắng là trống, vàng là đã đặt (lịch bắt đầu trong 30 phút tới hoặc đang trong thời gian giữ chỗ). Bấm vào một chỗ để check-in, đặt trước, gọi món hoặc hủy lịch tùy trạng thái.
- Phiên đang mở: chỗ, khách, giờ vào, thời gian đã ngồi, tạm tính (tiền chỗ theo phút cộng tiền món). Nút "Order thêm" mở trang gọi món với chỗ đó chọn sẵn.
- Nhắc nhở: khách sắp đến, chỗ sắp có khách đặt mà người cũ chưa về (nút Check-out), gói thành viên sắp hết giờ hoặc hết hạn.

### 3. Đặt chỗ

![Trang đặt chỗ](image_demo/datcho.png)

Khung bên trái để tạo lịch mới:

1. Chọn loại: Chỗ ngồi hoặc Phòng nhóm, nhập số người.
2. Chọn ngày bằng nút Hôm nay, Ngày mai hoặc chọn trên lịch. Sau 22:30, ngày mặc định tự chuyển sang hôm sau.
3. Chọn giờ bắt đầu và giờ kết thúc (mỗi mốc 30 phút, tới giờ đóng cửa). Chỉ nhận đặt trước tối đa 14 ngày.
4. Bấm chọn một chỗ trống trên sơ đồ. Chỗ mờ là không trống trong khung giờ đã chọn hoặc không đủ sức chứa.
5. Nhập số điện thoại khách. Khách cũ sẽ hiện tên; khách mới cần nhập thêm họ tên.
6. Kiểm tra dòng tóm tắt (chỗ, ngày, giờ, tiền tạm tính) rồi bấm "Đặt chỗ".

Khung bên phải là lịch đặt theo ngày, gom theo giờ bắt đầu. Với lịch còn hiệu lực có ba nút:

- **Check-in**: nhận khách, mở phiên ngồi và hóa đơn.
- **Đổi lịch**: đưa lịch lên khung bên trái để sửa giờ, chỗ, số người, rồi bấm "Lưu thay đổi".
- **Hủy**: hủy lịch sau khi xác nhận.

### 4. Gọi món (Order)

![Trang gọi món](image_demo/order.png)

1. Cột trái là các chỗ đang có khách. Chỉ chỗ đã check-in mới gọi món được; nếu chưa có khách nào, hãy check-in ở trang Tổng quan trước.
2. Cột giữa là thực đơn theo loại. Bấm "Thêm" để đưa món vào giỏ.
3. Cột phải là món đang chọn: chỉnh số lượng bằng nút trừ / cộng, nhập ghi chú (ví dụ ít đường), rồi bấm "Thêm vào hóa đơn".
4. Bên dưới hiện các món đã gọi của phiên và tổng tiền món.

Giá món luôn lấy từ cơ sở dữ liệu tại thời điểm lưu. Nếu một món đã ngừng bán thì cả lượt gọi không được lưu.

## Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ | C# |
| Giao diện | .NET MAUI (.NET 11), dựng giao diện hoàn toàn bằng C# |
| Cơ sở dữ liệu | SQL Server Express |
| Truy cập dữ liệu | Microsoft.Data.SqlClient 8.0, truy vấn có tham số và thủ tục lưu trữ |
| Bảo mật mật khẩu | PBKDF2-SHA256, 100.000 vòng, salt ngẫu nhiên |
| Font | Lexend |

Ứng dụng được thiết kế và kiểm tra cho Windows. Dự án vẫn khai báo Android, iOS và Mac Catalyst theo mẫu của .NET MAUI, nhưng chưa được kiểm tra trên các nền tảng đó; điện thoại không nên kết nối thẳng tới SQL Server mà cần thêm một Web API ở giữa.

## Yêu cầu cài đặt

- Windows 10 (bản 1809 trở lên) hoặc Windows 11.
- .NET SDK 11.
- Visual Studio bản hỗ trợ .NET 11, có cài workload ".NET Multi-platform App UI development".
- SQL Server Express với instance tên `SQLEXPRESS` (bản Developer hoặc LocalDB cũng chạy được, xem bước 3 bên dưới).
- SQL Server Management Studio (SSMS) hoặc công cụ dòng lệnh `sqlcmd` để chạy script tạo cơ sở dữ liệu.

## Cài đặt và chạy

**Bước 1. Tải mã nguồn**

```powershell
git clone https://github.com/daiphats/StudyCafe.git
cd StudyCafe
```

**Bước 2. Tạo cơ sở dữ liệu**

Cách nhanh nhất: **bấm đúp file `TaoDatabase.bat`** ở thư mục gốc dự án. File này tự tìm `schema.sql` và `seed.sql` trong folder dự án rồi tạo database, bảng, thủ tục và dữ liệu mẫu, không cần cài SSMS hay sqlcmd. Chỉ một file duy nhất, nên có thể gửi riêng file này và bỏ vào bất kỳ đâu trong folder dự án. Nếu máy chưa cài hoặc chưa bật SQL Server Express, cửa sổ sẽ báo rõ cần làm gì. Database đã có thì file giữ nguyên dữ liệu cũ, nên bấm lại nhiều lần cũng không sao.

Nếu muốn tự chạy script, chạy lần lượt ba file trong thư mục `StudyCafe_Ver1/Database`: `schema.sql`, rồi `seed.sql`, rồi `lenhcosodulieu.sql`. Máy đã có database từ trước chỉ cần chạy `lenhcosodulieu.sql` (hoặc bấm đúp lại `TaoDatabase.bat`, dữ liệu cũ giữ nguyên).

Dùng SSMS: kết nối tới `.\SQLEXPRESS`, mở từng file và bấm Execute.

Hoặc dùng dòng lệnh:

```powershell
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i StudyCafe_Ver1\Database\schema.sql
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i StudyCafe_Ver1\Database\seed.sql
```

- `schema.sql` tạo database `StudyCafe`, các bảng và thủ tục. Nếu database đã tồn tại, script dừng lại và không thay đổi gì.
- `seed.sql` thêm dữ liệu mẫu: 30 chỗ ngồi, 3 phòng, 8 món, 4 khách, 2 gói thành viên và 2 tài khoản. Script chỉ chạy khi database còn trống.

**Bước 3. Tên SQL Server (thường không cần làm gì)**

Cả `TaoDatabase.bat` và ứng dụng tự dò SQL Server trên máy theo thứ tự: `.\SQLEXPRESS` (bản Express), `localhost` (bản Developer hoặc bản cài mặc định), `(localdb)\MSSQLLocalDB` (LocalDB đi kèm Visual Studio). Ứng dụng dùng máy chủ đầu tiên có database `StudyCafe`, đăng nhập bằng tài khoản Windows đang dùng. Danh sách này nằm trong `StudyCafe_Ver1/Db.cs`.

Nếu lúc cài bạn đặt tên instance khác (ví dụ `.\ABC`), thêm tên đó vào danh sách `Servers` trong `Db.cs`, rồi tạo database bằng lệnh `cmd /c "set SC_SERVER=.\ABC&& TaoDatabase.bat"`.

**Bước 4. Chạy ứng dụng**

1. Mở `StudyCafe.slnx` bằng Visual Studio.
2. Chọn đích chạy là **Windows Machine**.
3. Bấm F5.

Hoặc chạy bằng dòng lệnh:

```powershell
dotnet build StudyCafe_Ver1\StudyCafe_Ver1.csproj -f net11.0-windows10.0.19041.0
dotnet run --project StudyCafe_Ver1\StudyCafe_Ver1.csproj -f net11.0-windows10.0.19041.0
```

## Tài khoản dùng thử

| Vai trò | Tên đăng nhập | Mật khẩu |
|---|---|---|
| Chủ quán | `chuquan` | `owner@123` |
| Nhân viên | `nhanvien` | `staff@123` |

Đây chỉ là tài khoản để thử, hãy đổi mật khẩu trước khi dùng thật (xem [Lưu ý bảo mật](#lưu-ý-bảo-mật)).

## Quy tắc nghiệp vụ

Các quy tắc dưới đây được kiểm tra trong thủ tục SQL nên luôn đúng, kể cả khi nhiều máy thao tác cùng lúc.

**Đặt chỗ**

- Giờ nhận đặt: từ ca sớm nhất đến ca muộn nhất trong bảng `CaLam` (mặc định 07:00 đến 23:00), giờ bắt đầu và kết thúc theo mốc 30 phút, trong cùng ngày. Đặt trước tối đa 14 ngày.
- Một khách (cùng SĐT) không giữ hai chỗ trùng giờ.
- Không đặt giờ đã qua.
- Hai lịch trên cùng một chỗ bị coi là trùng khi `bắt đầu mới < kết thúc cũ` và `kết thúc mới > bắt đầu cũ`. Lịch nối đuôi nhau (ví dụ 9:00–10:00 và 10:00–11:00) vẫn hợp lệ.
- Số người không vượt quá sức chứa của chỗ hoặc phòng.
- Số điện thoại khách gồm ít nhất 8 chữ số. Số chưa có trong hệ thống thì phải nhập họ tên để tạo khách mới.
- Chỉ đổi hoặc hủy được lịch đang ở trạng thái "Đã đặt". Đổi lịch không đổi được khách; muốn đổi khách thì hủy rồi đặt lịch mới.
- Phòng nhóm: app chọn sẵn phòng nhỏ nhất đủ chỗ và nhắc khi nhóm nhỏ chọn phòng lớn hơn cần thiết.

**Check-in**

- Khách đã đặt: check-in được từ 30 phút trước giờ đặt đến 15 phút sau giờ đặt. Quá 15 phút mà chưa đến thì lịch thành "Không đến" và chỗ được trả lại; khách đến muộn hơn thì check-in như khách đến thẳng.
- Chỗ đã đặt vẫn còn người ngồi lúc khách đặt tới: chuyển khách đặt sang chỗ trống khác cùng loại, đủ sức chứa.
- Khách đến thẳng: chọn chỗ đang trống; không nhận vào chỗ có lịch đặt bắt đầu trong 30 phút tới hoặc đang trong 15 phút giữ chỗ. Chỗ có lịch đặt muộn hơn trong ngày thì app nhắc giờ khách phải trả chỗ.
- Mỗi chỗ chỉ có tối đa một phiên đang mở.
- Check-in tạo một phiên ngồi và một hóa đơn trống.

**Gọi món**

- Chỉ gọi món cho chỗ đã check-in. Lịch đặt chưa check-in thì chưa gọi món được.
- Cả giỏ món được lưu trong một giao dịch: lỗi ở bất kỳ món nào thì không món nào được lưu.

**Tính tiền tạm**

- Tiền chỗ tạm tính theo phút từ lúc check-in nhân với giá giờ của chỗ. Chỗ ngồi chung 20.000đ/giờ; phòng 80.000đ, 110.000đ, 160.000đ/giờ (giá đổi được trong bảng `ChoNgoi`).
- Cách làm tròn khi thanh toán sẽ chốt khi làm phần check-out.

## Cơ sở dữ liệu

Cơ sở dữ liệu theo ERD của nhóm, gồm 14 bảng:

| Bảng | Nội dung |
|---|---|
| `VaiTro`, `NhanVien` | Vai trò và tài khoản nhân viên |
| `CaLam`, `PhanCa` | Ca làm và phân ca theo ngày |
| `KhachHang` | Khách, số điện thoại không trùng |
| `ChoNgoi` | Chỗ ngồi chung (`Cho`) và phòng nhóm (`Phong`), sức chứa, giá giờ |
| `DatCho` | Lịch đặt, trạng thái `DaDat` / `DaNhan` / `DaHuy` |
| `PhienSuDung` | Phiên ngồi, trạng thái `DangDung` / `DaDong` |
| `HoaDon` | Một hóa đơn cho mỗi phiên |
| `LoaiMon`, `Mon`, `ChiTietHoaDon` | Thực đơn và các món đã gọi |
| `GoiThanhVien`, `DangKyGoi` | Gói thành viên và gói khách đã mua |

Thủ tục lưu trữ:

| Thủ tục | Việc làm |
|---|---|
| `sp_LayKhach` | Tìm khách theo số điện thoại, chưa có thì tạo mới |
| `sp_DatCho` | Tạo lịch đặt mới hoặc đổi lịch, kiểm tra trùng giờ và sức chứa |
| `sp_HuyDat` | Hủy lịch đặt |
| `sp_CheckIn` | Check-in từ lịch đặt hoặc khách đến thẳng, tạo phiên và hóa đơn |

Các thủ tục báo lỗi bằng mã 50001 đến 50011. Ứng dụng dịch các mã này sang câu thông báo tiếng Anh hoặc tiếng Việt trong hàm `Db.Describe`. Danh sách mã lỗi có ở đầu phần thủ tục trong `schema.sql`.

Muốn tạo lại database từ đầu (sẽ mất toàn bộ dữ liệu):

```sql
ALTER DATABASE StudyCafe SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE StudyCafe;
```

Sau đó chạy lại `schema.sql` và `seed.sql`.

## Cấu trúc thư mục

```
StudyCafe/
├── README.md
├── StudyCafe.slnx                 Solution, mở bằng Visual Studio
├── TaoDatabase.bat                Bấm đúp để tạo database trên máy mới
├── image_demo/                    Ảnh màn hình dùng trong README
└── StudyCafe_Ver1/
    ├── App.xaml.cs                Khởi động app, form đăng nhập đè lên Dashboard, khóa cỡ cửa sổ
    ├── AppShell.xaml.cs           Khai báo các trang: Tổng quan, Đặt chỗ, Order
    ├── AppHeader.cs               Lớp AppPage: thanh trên dùng chung, tải lại dữ liệu, điều hướng
    ├── AppState.cs                Ngôn ngữ, người đăng nhập, định dạng tiền và thời gian
    ├── Theme.cs                   Màu, font, icon và các hàm tạo nút, thẻ, ô nhập
    ├── FormParts.cs               Sơ đồ chọn chỗ và ô nhập khách dùng chung
    ├── Models.cs                  Các kiểu dữ liệu hiển thị
    ├── Db.cs                      Toàn bộ truy vấn SQL Server và kiểm tra mật khẩu
    ├── LoginPage.cs               Form đăng nhập
    ├── DashboardPage.cs           Trang Tổng quan
    ├── BookingsPage.cs            Trang Đặt chỗ
    ├── CheckInPage.cs             Hộp check-in khách đến thẳng
    ├── OrderPage.cs               Trang gọi món
    ├── CheckoutPage.cs            Hộp check-out & thanh toán, phiếu thanh toán (UPD1.1)
    ├── Dialogs.cs                 Hộp thoại khóa: chặn đóng cửa sổ khi đang báo lỗi (UPD1.1)
    ├── Database/
    │   ├── schema.sql             Tạo database, bảng, thủ tục
    │   ├── seed.sql               Dữ liệu mẫu và tài khoản dùng thử
    │   ├── lenhcosodulieu.sql             UPD1.1: tính tiền và chốt hóa đơn (chạy lại nhiều lần được)
    │   ├── test.sql               Kiểm tra quy tắc đặt chỗ và check-in
    │   └── run-tests.ps1          Chạy kiểm tra trên một database tạm
    ├── Platforms/                 Mã riêng cho từng nền tảng
    └── Resources/                 Font, icon, ảnh, style
```

Mọi trang sau đăng nhập kế thừa `AppPage` và chỉ cần viết hàm `BuildBodyAsync()`. Để giao diện đồng bộ, trang mới chỉ dùng các hàm trong `Theme.cs` (`CardBox`, `PrimaryButton`, `Field`, `Chip`...) và chữ song ngữ qua `AppState.L("English", "Tiếng Việt")`, không khai báo màu hay font riêng.

## Kiểm thử

Kiểm tra các quy tắc đặt chỗ và check-in trên một database tạm tên `StudyCafe_Test`. Script tự tạo database tạm, chạy kiểm tra rồi xóa đi; database `StudyCafe` thật không bị đụng tới.

```powershell
powershell -ExecutionPolicy Bypass -File StudyCafe_Ver1\Database\run-tests.ps1
```

Kết quả đúng in ra dòng `ALL TESTS PASSED`. Các trường hợp được kiểm tra:

- Đặt trùng giờ bị từ chối; đặt nối đuôi được chấp nhận.
- Đổi lịch không bị coi là trùng với chính nó.
- Đặt quá sức chứa bị từ chối.
- Check-in lịch của ngày mai bị từ chối.
- Check-in hai lần vào cùng một chỗ bị từ chối.
- Hủy một lịch hai lần bị từ chối.
- Đặt chỗ: cùng khách đặt trùng giờ bị từ chối; đổi lịch sang khách khác bị từ chối; đặt quá 14 ngày bị từ chối; lịch quá giờ giữ chỗ thành "Không đến"; check-in chuyển sang chỗ khác khi chỗ đặt còn người.
- Check-out: tính tối thiểu 30 phút; số tiền đổi so với lúc xem thì bị từ chối; thanh toán hai lần bị từ chối; trừ đúng giờ gói thành viên.

Nếu SQL Server không phải `.\SQLEXPRESS`, thêm tham số `-Server <tên máy chủ>`.

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Đăng nhập báo lỗi cơ sở dữ liệu hoặc không kết nối được | Database nằm trong SQL Server của từng máy, không nằm trong folder dự án: máy mới phải cài SQL Server Express rồi bấm đúp `TaoDatabase.bat`. Nếu vẫn lỗi, đọc thông báo của `TaoDatabase.bat`: nó cho biết máy chưa cài SQL Server, dịch vụ chưa chạy, hay SQL Server có tên lạ (xem bước 3). |
| Báo sai tên đăng nhập hoặc mật khẩu dù nhập đúng | Kiểm tra đã chạy `seed.sql`; tài khoản có `TrangThai = 1` trong bảng `NhanVien`. |
| Build báo không chép được `StudyCafe_Ver1.exe` | Ứng dụng đang mở. Đóng hết cửa sổ Study Café rồi build lại. |
| Một chỗ hiện "Đang dùng" mãi | Chưa có chức năng check-out. Khi thử nghiệm, tạo lại database theo hướng dẫn ở mục [Cơ sở dữ liệu](#cơ-sở-dữ-liệu). |
| Trang Đặt chỗ báo hôm nay đã hết giờ nhận đặt | Sau 22:30 không còn mốc giờ nào trong ngày; chọn ngày khác. |

## Hướng phát triển

Các việc còn lại được đánh dấu `TODO [...]` trong code (tìm bằng Ctrl+F hoặc mở View, Task List trong Visual Studio):

1. **Check-out và thanh toán**: tính tiền chỗ theo quy tắc làm tròn hoặc trừ giờ gói, chốt hóa đơn, đóng phiên, in hóa đơn.
2. **Bán gói thành viên** và xem gói của khách.
3. **Thêm khách** và trang Khách và gói.
4. Các trang Sơ đồ chỗ, Hóa đơn, Thực đơn, Thống kê, Nhân viên và ca.
5. Lấy ca làm thật từ bảng `PhanCa`, gom thông báo vào nút chuông.
6. Ảnh quán, ảnh phòng, ảnh món, ảnh đại diện nhân viên.
7. Đưa chuỗi kết nối ra file cấu hình khi database nằm trên máy khác.
8. Đặt món trước khi khách đến và bán mang đi.

## Lưu ý bảo mật

- Repo đang để công khai, nên tài khoản dùng thử trong `seed.sql` ai cũng thấy. Trước khi dùng thật, đổi mật khẩu hoặc tạo tài khoản mới với mật khẩu băm khác, và không đưa mật khẩu thật lên repo.
- Chuỗi kết nối dùng Windows Authentication nên không chứa mật khẩu SQL Server. Nếu chuyển sang tài khoản SQL, đừng ghi mật khẩu vào code.
- Mọi truy vấn đều dùng tham số, không ghép chuỗi, để tránh SQL injection.
