# PROMPT UPD1.2 – Study Café (giao cho AI lập trình)

> **Cách dùng:** dán toàn bộ file này vào AI (Claude, ChatGPT, Copilot…) đang mở repo StudyCafe, hoặc để file ở thư mục gốc repo và bảo AI "đọc PROMPT_UPD1.2.md rồi làm Giai đoạn A". **Làm từng giai đoạn một**, build và chạy thử xong mới sang giai đoạn sau.

---

## 0. Vai trò và nguyên tắc bắt buộc

Bạn là lập trình viên C# .NET MAUI tiếp tục dự án **Study Café** (đồ án môn Lập trình trên Windows). Dự án đang chạy được. Nhiệm vụ: làm tiếp các yêu cầu ở mục 3 **mà không làm hỏng phần đã có**.

**Trước khi viết bất kỳ dòng code nào**, đọc theo thứ tự: `README.md` → `StudyCafe_Ver1/Frontend/AppHeader.cs` → `Frontend/Theme.cs` → `Business/Db.cs` → `Business/Models.cs` → `Database/schema.sql` → `Database/lenhcosodulieu.sql` (bản UPD1.1) → `Database/upd1_2.sql` → file của trang bạn sắp sửa.

Quy tắc không được vi phạm:

1. **Không viết lại cả file.** Chỉ sửa đúng đoạn cần sửa. Không đổi tên lớp, hàm, file, cột, bảng, tham số thủ tục đang có.
2. **Giao diện viết bằng C#**, không tạo trang XAML. Trang sau đăng nhập kế thừa `AppPage` và chỉ viết `BuildBodyAsync()`. Chỉ dùng hàm trong `Theme.cs` (`CardBox`, `PrimaryButton`, `OutlineButton`, `SmallButton`, `Chip`, `Field`, `Segmented`, `Badge`, `Icon`, `ImagePlaceholder`, `OnTap`…), không tự khai màu/font.
3. **Mọi chữ hiển thị phải song ngữ**: `AppState.L("English", "Tiếng Việt")`. Tiền: `AppState.Money(...)`. Thời lượng: `AppState.Duration(...)`.
4. **Quy tắc nghiệp vụ nằm trong SQL Server** (thủ tục, transaction, khóa dòng `with (updlock, holdlock)`), không chỉ kiểm tra ở app. App chỉ hiển thị và gọi thủ tục. Số tiền luôn do database tính.
5. **SQL mới** viết tiếp vào file `StudyCafe_Ver1/Database/upd1_2.sql` (đã tạo ở Giai đoạn A, đã có trong `TaoDatabase.bat` và `run-tests.ps1`):
   - chạy lại nhiều lần không lỗi, không mất dữ liệu: `create or alter`, `if not exists (...)`, `if col_length('Bang','Cot') is null alter table ...`;
   - từ khóa SQL viết **chữ thường**; dòng đầu là `use StudyCafe;` (giữ đúng chữ hoa `StudyCafe` vì script test thay tên này);
   - **tên bảng / cột / tham số viết ĐÚNG hoa thường như `schema.sql`** (PascalCase: `NgayHetHan`, `ChiTietHoaDon`, `DonGia`…). SQL Server cài collation tiếng Việt (`Vietnamese_CI_AS`) coi "th", "ng" là một chữ cái nên `ngayhethan` ≠ `NgayHetHan` và báo `Invalid column name`. Tên tự đặt mới (bảng, cột, alias) cũng viết một kiểu và dùng đúng kiểu đó ở mọi chỗ.
6. **Mã lỗi** thủ tục: dùng tiếp từ **50020** trở lên (50001–50019 đã dùng), và thêm câu dịch EN/VI vào `Db.Describe`.
7. **Mã trạng thái** giữ đúng chữ hoa/thường đang dùng: `DaDat`, `DaNhan`, `DaHuy`, `KhongDen`, `DangDung`, `DaDong`, `Mo`, `DaTT`. Code C# so sánh chuỗi có phân biệt hoa thường.
8. **Mỗi quy tắc SQL mới phải có bài kiểm tra** trong `Database/test.sql` (chèn trước dòng `PRINT 'ALL TESTS PASSED';`, đánh số lỗi test từ `51025` trở lên — 51001–51024 đã dùng, viết như các test có sẵn).
9. **Quy tắc tính giờ** ở `dbo.fn_sophuttinhtien` (SQL) và `Billing.ChargedMinutes` (`Models.cs`) phải luôn giống hệt nhau. Không đổi trừ khi được yêu cầu.
10. Hộp thoại quan trọng (lỗi, xác nhận thanh toán, xóa) dùng `Dialogs.AlertAsync` / `Dialogs.ConfirmAsync` (khóa nút X cửa sổ khi đang mở).
11. **Sau mỗi giai đoạn**: build sạch không lỗi (`Build → Rebuild Solution`), chạy `TaoDatabase.bat`, chạy `run-tests.ps1` ra `ALL TESTS PASSED`, chạy thử bằng tay theo "Tiêu chí xong", cập nhật `README.md` (mục Tính năng, Quy tắc nghiệp vụ, Cấu trúc thư mục, Kiểm thử).
12. Gặp chỗ yêu cầu mơ hồ hoặc phải đổi thiết kế đã chốt ở mục 2: **dừng lại hỏi**, không tự quyết.
13. Cuối mỗi giai đoạn trả lời theo mẫu: *Đã làm* / *File đã sửa* / *SQL mới* / *Cách thử* / *Còn lại hoặc rủi ro*.

---

## 1. Hiện trạng (đã xong ở UPD1.1, không làm lại)

| Việc | Đã có | Ở đâu |
| --- | --- | --- |
| Check-out & thanh toán | Xem hóa đơn tạm tính, trừ giờ gói, tiền mặt / chuyển khoản / thẻ, tiền thối, giảm giá (chỉ chủ quán), phiếu `.txt` | `CheckoutPage.cs`, `sp_xemhoadon`, `sp_chothoadon`, `fn_tinhtien` |
| Popup lỗi đăng nhập | Hộp thoại khóa, không đóng được cửa sổ khi popup mở | `Dialogs.cs`, `App.xaml.cs`, `Platforms/Windows/WindowCloseButton.cs` |
| Lịch không đến | Quá 15 phút giữ chỗ → `KhongDen`, trả chỗ | `sp_capnhatkhongden` |
| Check-in sang chỗ khác | Chỗ đặt còn người → chọn chỗ trống khác | `sp_CheckIn @MaChoMoi`, `AppHeader.ConfirmCheckInAsync` |
| Cảnh báo vãng lai | Nhắc giờ trả chỗ; Nhắc nhở "chỗ sắp có khách đặt" | `CheckInPage.cs`, `Db.RemindersAsync` |
| Phòng vừa đủ | Chọn sẵn phòng nhỏ nhất đủ chỗ | `BookingsPage.RoomAdvice` |
| Khách trùng lịch / đổi khách | Chặn (50017, 50018) | `sp_DatCho` |
| Giờ kết thúc linh hoạt, giờ mở cửa từ `CaLam`, đặt trước tối đa 14 ngày | Có (50019, `Db.MaxAdvanceDays = 14`) | `BookingsPage.cs`, `sp_DatCho` |

**Giai đoạn A (UPD1.2) đã xong ngày 17/12/2026, không làm lại:**

| Việc | Đã có | Ở đâu |
| --- | --- | --- |
| A1 Họ tên + SĐT luôn hiện, tự điền khách cũ | Có | `CustomerInput` (`Frontend/FormParts.cs`) |
| A2 Hàng 7 nút ngày + ô lịch | Có | `BookingsPage.FormCard`, `DayLabel` |
| A3 Phòng 4, Phòng 5; ô phòng ≥ 96 có người đặt + giờ; thẻ "Phòng hôm nay"; nhãn "Giờ kết thúc · thời lượng" | Có | `upd1_2.sql`, `SpotPicker` (`NowDetail`, tham số `detail`), `Db.ConflictsAsync`, `Db.RoomsTodayAsync`, `DashboardPage.RoomsTodayCard` |
| A4 Đo `[Perf]`, `Task.WhenAll`, debounce 300 ms, vẽ lại một phần (Order chọn chỗ, đổi ngày xem lịch), cache thực đơn 30 giây, Dashboard tự tải lại 30 giây và giữ vị trí cuộn | Có | `AppPage.ReloadAsync`, `DashboardPage`, `BookingsPage`, `OrderPage`, `Db.MenuAsync` |
| A4.5 `CollectionView` | **Chưa làm**: trang nằm trong một `ScrollView` chung nên `CollectionView` không ảo hóa được; làm cùng B2 khi dựng lại lưới thực đơn | — |
| A5 P7 gợi ý giờ trống, P10 tách luồng ghế / phòng | Có | `BookingsPage.SuggestAsync`, `SpotDetail`, `RefreshSpotsAsync` |

**Giai đoạn B (UPD1.2) đã xong ngày 17/12/2026, không làm lại:**

| Việc | Đã có | Ở đâu |
| --- | --- | --- |
| B1 10 loại món, 49 món, cột `Mon.HinhAnh` | Có, **chưa có file ảnh** (HinhAnh đều null, hiện khung chờ) | `upd1_2.sql` |
| B2 Lưới thẻ món, tab loại, tìm không dấu, sắp xếp, chip ghi chú nhanh, công tắc chế độ | Có | `OrderPage.MenuCard`, `ShowGrid`, `Fold`, `CartContent`; `Db.SoldLastWeekAsync` |
| B3 Đơn quầy, thẻ rung 1..30, "Đơn đang pha" | Có | `sp_taodonquay`, `sp_doitrangthaipha`; `Db.CreateCounterOrderAsync`, `CounterOrdersAsync`, `SetBrewStateAsync`; `OrderPage.CounterOrdersCard` |
| B4 `GioDuKienRa`, `sp_giahan`, nút +30p / +1 giờ, tô dòng quá giờ | Có | `upd1_2.sql` (gồm `sp_CheckIn` bản mới); `Db.ExtendAsync`; `DashboardPage.SessionsCard` |
| 2.1 Xếp chỗ tự động, chọn giờ dự kiến về khi check-in | Có | `CheckInPage.AutoAssign`, `LoadLeaveOptionsAsync` |
| A4.5 `CollectionView` | **Vẫn chưa làm**: lưới món dùng `Grid` 3 cột thường | — |

**Giai đoạn C (UPD1.2) đã xong ngày 17/12/2026, không làm lại:**

| Việc | Đã có | Ở đâu |
| --- | --- | --- |
| C1 `NhanVien.PinHash`, PIN thử 1234 / 9999, màn hình khóa, tự khóa 5 phút, sai 5 lần khóa 1 phút | Có; gõ PIN chỉ bằng bàn phím số trên màn hình | `sp_ghinhanpin`; `LockPage`, `App.LockAsync` / `HookIdle`; `Db.PinLoginAsync` |
| C2 `ChamCong`, Vào ca / Tan ca, "Thông tin của tôi" (Mã NV + PIN) | Có | `sp_vaoca`, `sp_tanca`; `MyInfoPage`; `Db.MyInfoAsync` |
| C3 Trang khách: tìm, thêm, sửa tên, lần ghé, gói, lịch sắp tới | Có | `sp_themkhach`, `sp_suakhach`; `CustomersPage` |
| C4 Nhân viên & ca, Doanh thu & thống kê, Thực đơn; kiểm tra quyền chủ quán trong SQL | Có | `sp_kiemtrachuquan`, `sp_luunhanvien`, `sp_datpin`, `sp_phanca`, `sp_luumon`; `StaffPage`, `ReportsPage`, `MenuAdminPage` |
| C5 Bán gói (doanh thu = `HoaDon` loại `Goi`), `KhuyenMai`, chọn một khuyến mãi lớn nhất trong `fn_khuyenmai` / `sp_xemhoadon` / `sp_chothoadon`, dòng KM trên hóa đơn và phiếu | Có; **chưa có** thêm / sửa loại gói (`GoiThanhVien`) | `sp_bangoi`, `sp_luukhuyenmai`; `SellPlanPage`, `PromosPage`, `CheckoutPage` |

Mã lỗi giai đoạn C: 50026–50033. Test SQL: 51043–51056.

**Giai đoạn D (UPD1.2) đã làm và thử trên app ngày 18/12/2026 (chưa thử: hộp Check-in, Check-out, Bán gói, Thông tin của tôi ở cỡ nút mới):**

| Việc | Đã có | Ở đâu |
| --- | --- | --- |
| Chuẩn cảm ứng 2.3 | Nút chính 52, nút nhỏ 44, chip 48, ô nhập 52, chữ ≥ 14, khoảng cách 8; − / + cho số người; ô số dùng `Keyboard.Numeric` (đã có) | `Theme.cs`; `BookingsPage` (số người) |
| Trạng thái rỗng | Biểu tượng + câu hướng dẫn ở mọi danh sách | `Theme.EmptyState` |
| Đang xử lý, chống bấm hai lần | Nút mờ + "Đang lưu…" ở mọi nút ghi | `Theme.OnSave` |
| Thông báo tự tắt | Toast 2,5 giây sau khi lưu thành công | `AppPage.ShowToast`, `NextToast`, `TryAsync(action, done)` |
| Lỗi dễ hiểu | Lỗi kết nối / lỗi lạ có hướng dẫn, không hiện câu kỹ thuật; lỗi do app tự báo dùng `Db.AppError` | `Db.Describe` |
| Nút "đang phát triển" | Ẩn Sơ đồ chỗ, Hóa đơn, nút chuông | `AppHeader.BuildHeader` |
| Bảng kiểm tra nghiệp vụ | Có | README, mục Kiểm thử |
| Số tiền ≥ 18 ở mọi chỗ | **Chưa rà hết** (tổng tiền đã to; số tiền trong bảng vẫn 14) | — |

Quy tắc tính tiền chỗ: tới 30 phút tính 30 phút; sau đó làm tròn lên mỗi 30 phút, ân hạn 5 phút. Gói theo ngày miễn tiền chỗ; gói theo giờ trừ giờ trước. Gói chỉ áp dụng cho chỗ ngồi chung.

---

## 2. Thiết kế đã chốt (làm theo, không tự đổi)

### 2.1. Hai kiểu khách tại quầy (trả lời yêu cầu 5 và 6)

Study café **bán thời gian ngồi học**, đó là điểm khác Starbucks, nên **giữ sơ đồ chỗ** cho khách ngồi tính giờ. Khách chỉ mua đồ thì đi luồng **đơn quầy** kiểu Starbucks.

| Kiểu | Khi nào | Luồng | Tính giờ |
| --- | --- | --- | --- |
| **Đơn quầy** (mang đi / ngồi tạm không tính giờ) | Khách chỉ mua đồ | Gọi món → thanh toán ngay → phát **thẻ rung số N** → pha chế → bấm "Xong" (thẻ rung báo) → "Đã giao" thì thu hồi thẻ | Không |
| **Ngồi học** (vãng lai hoặc đặt trước) | Khách ngồi học, ngồi nhóm | Check-in vào chỗ/phòng → gọi món ghi vào hóa đơn của chỗ → gia hạn nếu cần → check-out & thanh toán | Có |

- Check-in vãng lai thêm nút **"Xếp chỗ tự động"**: lấy chỗ trống đầu tiên không có lịch trong 2 giờ tới. Nhân viên không bắt buộc bấm đúng ô trên sơ đồ.
- Phiên ngồi có **giờ dự kiến về** (`GioDuKienRa`): phiên từ lịch đặt = giờ kết thúc lịch; vãng lai thì nhân viên chọn khi check-in (mặc định +2 giờ, cho phép "Chưa rõ").
- **Gia hạn**: nút "+30 phút" / "+1 giờ" trên dòng phiên ở Dashboard. Database kiểm tra không trùng lịch đặt kế tiếp của chỗ đó và không quá giờ đóng cửa. Nếu là phiên từ lịch đặt thì đồng thời dời `DatCho.GioKT`.

### 2.2. Thiết bị và vai trò (yêu cầu 11 và 14)

| Chế độ | Thiết bị | Ai dùng | Đăng nhập | Thấy gì |
| --- | --- | --- | --- | --- |
| **Quầy** | Máy tính bảng của quán, cảm ứng | Nhiều nhân viên dùng chung | Chọn tên mình + **mã PIN 4–6 số** (bàn phím số to trên màn hình). Tự khóa sau 5 phút không thao tác | Màn hình làm việc: Dashboard, Check-in, Order, Đơn quầy, Đặt chỗ, Check-out, Khách hàng |
| **Cá nhân** | Bất kỳ | Một nhân viên | Từ màn hình đăng nhập bấm "Thông tin của tôi" → nhập **Mã NV + PIN** | Màn hình riêng, không phải màn hình làm việc: thông tin cá nhân, ca tuần này, giờ đã làm tuần/tháng, nút Vào ca / Tan ca |
| **Chủ quán** | Máy tính | Chủ quán | Tên đăng nhập + mật khẩu (như hiện tại) | Thêm: Nhân viên & ca, Doanh thu & thống kê, Thực đơn, Gói & khuyến mãi |

- Mọi thao tác ghi `MaNV` của người đang đứng quầy (đã có `AppState.StaffId`). Đổi người đứng quầy = khóa màn hình rồi nhập PIN người khác, **không** cần đăng xuất.
- Vân tay: Windows Hello chỉ xác minh chủ tài khoản Windows của máy, **không** phân biệt được nhân viên nào trên máy dùng chung. Vì vậy dùng **PIN**; vân tay ghi là hướng phát triển.
- Thủ tục dành riêng cho chủ quán phải tự kiểm tra `MaVaiTro = 1` của `@MaNV` truyền vào (mã lỗi mới), không chỉ ẩn nút trên giao diện.

### 2.3. Chuẩn cảm ứng (áp dụng cho mọi màn hình, yêu cầu 14 và 15)

- Vùng bấm tối thiểu **48×48**, nút chính cao **≥ 52**, khoảng cách giữa các nút **≥ 8**. `Theme.SmallButton` hiện cao 32: tăng lên 44, hoặc tạo thêm `Theme.TouchButton`.
- Chữ nội dung **≥ 14**, số tiền **≥ 18**. Không có chức năng chỉ hiện khi rê chuột (tooltip chỉ là phụ).
- Ô nhập số (tiền, số người, PIN) dùng bàn phím số trên màn hình hoặc `Keyboard.Numeric`. Thêm nút **+ / −** cho số lượng và số người.
- Thao tác xóa / hủy / thanh toán luôn có bước xác nhận. Sau thao tác thành công hiện thông báo ngắn tự tắt (không bắt bấm OK).
- Bố cục thiết kế cho màn hình ngang **1280×800**, không cuộn ngang.

---

## 3. Việc cần làm, chia giai đoạn

Thứ tự ưu tiên: **A → B → C → D**. Số `[n]` là số thứ tự trong note gốc của nhóm.

### Giai đoạn A – Sửa nhanh, ít rủi ro

**A1. Form đặt chỗ hiện cả Họ tên và SĐT [7]**
- Sửa `CustomerInput` (`FormParts.cs`): luôn hiện ô **Họ tên khách** ở trên, **SĐT** ở dưới. Gõ đủ SĐT mà tìm thấy khách cũ thì tự điền tên (chỉ khi ô tên đang trống) và hiện "Khách cũ". Khách mới thì giữ tên đã gõ.
- *Xong khi:* mở form đặt chỗ thấy ngay 2 ô; gõ `0900000001` tự điền "Lan Anh".

**A2. Chọn ngày đặt nhanh [8]**
- Giữ giới hạn **14 ngày** (đã ≥ 1 tuần, sửa ở `Db.MaxAdvanceDays` và `sp_DatCho` nếu nhóm muốn đổi). Thay hai nút Hôm nay / Ngày mai bằng **hàng 7 nút ngày** (T2 16/12, T3 17/12, …), vẫn giữ ô chọn lịch cho ngày xa hơn.
- *Xong khi:* bấm 1 lần chọn được bất kỳ ngày nào trong 7 ngày tới.

**A3. Phòng nhóm to hơn, thêm phòng, bảng phòng hôm nay [9]**
- `upd1_2.sql`: thêm phòng nếu chưa có (ví dụ Phòng 4 – 2 người – 50.000đ/giờ, Phòng 5 – 8 người – 140.000đ/giờ).
- Ô phòng trên sơ đồ Dashboard và `SpotPicker` cao **≥ 96**, hiện tên phòng, sức chứa, giá, trạng thái, và nếu đang dùng / đã đặt thì hiện tên người đặt + giờ.
- Form đặt phòng: chọn **giờ bắt đầu** và **thời lượng sử dụng** (đã có giờ kết thúc, hiện rõ thời lượng).
- Dashboard thêm thẻ **"Phòng hôm nay"**: bảng gồm Phòng · Người đặt · SĐT · Số người · Bắt đầu–Kết thúc · Trạng thái (Sắp tới / Đang dùng / Đã xong / Không đến), sắp theo giờ.
- *Xong khi:* đặt phòng 3 người 14:00–16:00 thì Dashboard hiện đúng dòng đó.

**A4. Chống giật lag [10]**
- Đo trước: bọc `ReloadAsync` của từng trang bằng `Stopwatch`, ghi `Debug.WriteLine` thời gian đọc database và dựng giao diện.
- Sửa theo thứ tự:
  1. Các truy vấn độc lập trong `BuildBodyAsync` chạy song song (`Task.WhenAll`), ví dụ Dashboard đang gọi lần lượt 5 truy vấn.
  2. **Debounce 300 ms** cho ô SĐT (`CustomerInput`) và ô số người (`BookingsPage`) trước khi truy vấn.
  3. Thao tác nhỏ (chọn món, đổi số lượng, chọn chỗ) chỉ vẽ lại phần liên quan, **không** gọi `ReloadAsync()` cả trang.
  4. Lưu tạm (cache) thực đơn và danh sách chỗ trong vài giây giữa các lần vẽ lại.
  5. Danh sách dài (thực đơn, khách hàng) dùng `CollectionView` thay cho `VerticalStackLayout` chứa hàng trăm `Border`.
- Nhắc nhóm: chạy thử độ mượt bằng cấu hình **Release**, vì Debug của MAUI trên Windows chậm hơn nhiều.
- *Xong khi:* Dashboard tải lại dưới 300 ms trên máy dev (đo bằng log), gõ SĐT không khựng.

**A5. Đặt chỗ đợt 2 (đã chốt với nhóm)**
- **P7 – Gợi ý giờ trống:** khi không còn chỗ, quét các mốc 30 phút trong ±3 giờ quanh giờ đã chọn, hiện tối đa 3 gợi ý dạng nút ("Chỗ A4 · 14:00–16:00", "Phòng 2 · 15:00–17:00"). Bấm vào là điền sẵn form.
- **P10 – Tách luồng ghế và phòng:** "Book a seat" không hỏi số người (ghế = 1 người); "Book a room" hỏi số người **trước**, rồi mới hiện phòng vừa đủ.

### Giai đoạn B – Order đa dạng và đơn quầy

**B1. Thực đơn đa dạng [12]**
- `upd1_2.sql` thêm loại món và món nếu chưa có (mỗi loại 4–8 món, giá thực tế): Cà phê · Trà & Trà sữa · Nước giải khát · Nước tăng lực · Nước ép · Sinh tố · Đồ uống khác (đá xay, cacao, sữa chua) · Đồ ăn nhanh · Đồ ăn nhẹ.
- Thêm cột `Mon.HinhAnh varchar(100) null` (tên file ảnh). Ảnh đặt ở `Resources/Images/`; tên file **chữ thường, chỉ chữ / số / gạch dưới, bắt đầu bằng chữ** (luật của MAUI), ví dụ `ca_phe_sua.png`. Chưa có ảnh thì hiện `Theme.ImagePlaceholder`.
- Ảnh do nhóm tự chụp hoặc lấy nguồn miễn phí bản quyền (Pexels, Unsplash). **Không** lấy ảnh có logo thương hiệu.

**B2. Giao diện Order mới [12]**
- Thẻ món dạng lưới (ảnh, tên, giá, nút Thêm to); hàng tab loại món ở trên.
- **Ô tìm kiếm** không phân biệt dấu và hoa thường ("ca phe" ra "Cà phê sữa"): bỏ dấu bằng `string.Normalize(NormalizationForm.FormD)` rồi lọc ký tự `UnicodeCategory.NonSpacingMark`, đổi `đ` → `d`.
- **Sắp xếp:** Bán chạy (theo số lượng bán 7 ngày) · Giá tăng · Giá giảm · Tên A–Z.
- Ghi chú nhanh dạng chip: Ít đá · Không đá · Ít đường · Không đường · Size L. Vẫn giữ ô ghi chú tự do.
- Đầu trang Order có công tắc **"Ghi vào chỗ đang ngồi" / "Đơn quầy"**.

**B3. Đơn quầy + thẻ rung [5, 6]**
- `upd1_2.sql` sửa bảng `HoaDon` (viết an toàn, chạy lại được):
  - `MaPhien` cho phép NULL. Bỏ ràng buộc UNIQUE cũ trên `MaPhien` (tìm tên trong `sys.key_constraints` / `sys.indexes`), thay bằng `create unique index ... on HoaDon(MaPhien) where MaPhien is not null`.
  - Thêm cột `LoaiHD varchar(10) not null default 'Phien'` (check `'Phien'`, `'Quay'`), `SoTheRung int null`, `TrangThaiPhaChe varchar(10) null` (check `'Cho'`, `'DangLam'`, `'Xong'`, `'DaGiao'`), `MaNV int null` (references `NhanVien`).
  - Chỉ mục duy nhất: một thẻ rung chỉ gắn với một đơn chưa giao (`where SoTheRung is not null and TrangThaiPhaChe in ('Cho','DangLam','Xong')`).
- Thủ tục tạo đơn quầy làm **tất cả trong một transaction**: tạo hóa đơn `LoaiHD = 'Quay'`, thêm món (giá lấy từ bảng `Mon`), tính tổng, thanh toán (`DaTT`), cấp **số thẻ rung nhỏ nhất đang rảnh trong 1..30** (khóa để hai máy không cấp trùng). Hết thẻ thì báo lỗi.
- Trang Order có danh sách **"Đơn đang pha"** với nút Bắt đầu pha → Xong → Đã giao (thu hồi thẻ).
- Kiểm tra: các truy vấn đang `JOIN HoaDon` với `PhienSuDung` (`SessionsAsync`, `BillAsync`) vẫn đúng; doanh thu tuần và Bán chạy hôm nay tính cả đơn quầy.
- Test SQL: cấp thẻ không trùng; hết thẻ thì báo lỗi; giao xong thẻ được dùng lại; đơn quầy không hiện trong Phiên đang mở.

**B4. Giờ dự kiến về và gia hạn [5]** (theo mục 2.1)
- Cột `PhienSuDung.GioDuKienRa datetime2(0) null`; thủ tục gia hạn có kiểm tra trùng lịch và giờ đóng cửa; nút +30 phút / +1 giờ trên dòng phiên ở Dashboard; tô màu dòng **quá giờ dự kiến**.
- Test SQL: gia hạn bị chặn khi đè lên lịch đặt kế tiếp.

### Giai đoạn C – Vai trò, nhân viên, gói và khuyến mãi

**C1. Quầy dùng chung + PIN [11, 14]** (theo mục 2.2)
- Cột `NhanVien.PinHash varchar(200) null` (băm PBKDF2 như mật khẩu, dùng lại lớp `Password`). Seed PIN thử: nhân viên `1234`, chủ quán `9999`, ghi vào README như tài khoản thử.
- Màn hình khóa: lưới thẻ nhân viên (tên + ảnh chờ) → bàn phím PIN số to. Tự khóa sau 5 phút không chạm.
- Nhập sai PIN 5 lần liên tiếp thì khóa 1 phút.

**C2. Màn hình cá nhân của nhân viên [11]**
- Bảng `ChamCong(MaCC int identity, MaNV, Ngay date, GioVao datetime2(0), GioRa datetime2(0) null)`; thủ tục Vào ca / Tan ca (không vào ca hai lần khi chưa tan ca).
- Màn hình: họ tên, vai trò; ca tuần này (từ `PhanCa` + `CaLam`); tổng giờ làm tuần này / tháng này; lịch sử 10 lần chấm công gần nhất. **Không** có nút nghiệp vụ quán.

**C3. Khách hàng cá nhân (nhân viên quản lý) [11]**
- Trang Khách hàng: tìm theo tên hoặc SĐT, thêm, sửa tên; xem lịch sử ghé quán (phiên, tổng chi), gói đang có, lịch đặt sắp tới.

**C4. Trang chủ quán [11]**
- **Nhân viên & ca:** thêm / sửa / ngừng nhân viên, đặt lại PIN, phân ca theo tuần (bảng `PhanCa`), xem giờ làm từ `ChamCong`.
- **Doanh thu & thống kê:** theo ngày / tuần / tháng; tách tiền chỗ, tiền món, đơn quầy, bán gói; top món; giờ cao điểm.
- **Thực đơn:** thêm / sửa / ngừng bán món, đổi giá, đặt tên file ảnh.
- Mọi thủ tục ghi ở đây kiểm tra vai trò chủ quán trong SQL.

**C5. Gói thành viên và ưu đãi [13]**
- **Bán gói:** chọn khách (SĐT) → chọn gói → thanh toán → tạo `DangKyGoi` (`NgayBD` = hôm nay, `NgayHetHan` = hôm nay + `SoNgayHL`, `GioConLai` = `SoGio`). Ghi doanh thu bán gói (bảng hóa đơn hoặc bảng riêng, chọn một và giải thích).
- **Khuyến mãi:** bảng `KhuyenMai` (tên, loại `PhanTram` / `SoTien`, giá trị, áp dụng cho `Mon` / `Cho` / `TongHD`, chỉ cho thành viên hay không, khung giờ, ngày bắt đầu–kết thúc, đơn tối thiểu, đang bật).
- **Thuật toán:** khi xem và chốt hóa đơn, database tự chọn **một** khuyến mãi hợp lệ cho số tiền giảm lớn nhất (không cộng dồn). Giảm giá tay của chủ quán cộng thêm sau. Tổng giảm không vượt tạm tính.
- Logic khuyến mãi đặt trong `fn_tinhtien` / `sp_xemhoadon` / `sp_chothoadon` để số xem trước và số chốt **luôn khớp**. Giữ cơ chế `@tongdaxem` (mã 50013).
- Hiện dòng khuyến mãi trên hóa đơn và phiếu thanh toán.
- Test SQL: chọn đúng khuyến mãi lớn nhất; ngoài khung giờ không áp dụng; không cộng dồn.

### Giai đoạn D – Rà soát UX/UI toàn bộ [15]

- Áp chuẩn cảm ứng mục 2.3 cho mọi màn hình.
- Mọi danh sách có trạng thái rỗng (biểu tượng + câu hướng dẫn).
- Mọi thao tác ghi có trạng thái đang xử lý (nút mờ + chữ "Đang lưu…"), chống bấm hai lần.
- Thông báo lỗi nói rõ phải làm gì tiếp, không hiện lỗi kỹ thuật thô.
- Nút "đang phát triển" còn sót: làm nốt hoặc ẩn.
- Lập bảng kiểm tra từng nghiệp vụ (đặt chỗ, check-in, order, đơn quầy, gia hạn, check-out, bán gói, quản lý) gồm: các bước, kết quả mong đợi, đã kiểm tra chưa.

### Ngoài phạm vi lần này

- Ra lệnh bằng chat với bot để máy tự làm quy trình (đề xuất tính năng 1): ghi vào mục Hướng phát triển của README, **chưa làm**.
- In thẳng ra máy in, thanh toán QR tự động, app cho khách trên điện thoại.

---

## 4. Thông tin kỹ thuật cần biết

- `.NET MAUI` trên `.NET 11`, chạy **Windows Machine**. Solution: `StudyCafe.slnx`. Database: SQL Server Express, tên `StudyCafe`. App tự dò `.\SQLEXPRESS` → `localhost` → `(localdb)\MSSQLLocalDB`.
- `Db.cs`: truy vấn qua `QueryAsync(sql, map, params)` và `ExecAsync(proc, params)`; transaction nhiều bước làm như `AddToBillAsync`.
- `AppPage` (`AppHeader.cs`): thanh menu chung; `ReloadAsync()` đọc lại database và vẽ lại trang; `TryAsync(...)` chạy thao tác ghi rồi tải lại trang; thêm trang mới vào menu ở `BuildHeader` + `OnNavigate`, và khai báo route trong `AppShell.xaml.cs`.
- Hộp check-in và hộp thanh toán mở dạng modal (`Navigation.PushModalAsync`) và nhận một hàm `onDone` để trang gọi tải lại.
- Tài khoản thử: chủ quán `chuquan` / `owner@123`; nhân viên `nhanvien` / `staff@123`.

## 5. Bàn giao mỗi giai đoạn

1. Build sạch (0 lỗi). Cảnh báo mới phải giải thích.
2. `TaoDatabase.bat` chạy được trên **database đã có dữ liệu** (không xóa dữ liệu cũ).
3. `run-tests.ps1` ra `ALL TESTS PASSED`.
4. Chạy thử bằng tay tất cả "Xong khi" của giai đoạn đó, cả tiếng Anh và tiếng Việt.
5. README cập nhật. Commit riêng mỗi giai đoạn, tên commit dạng `UPD1.2-A: ...`.
