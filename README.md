# Study Café

Ứng dụng quản lý quán cà phê học bài (study café) dành cho nhân viên và quản lý quán: đăng nhập theo ca, xem tình trạng chỗ ngồi và phòng nhóm, đặt chỗ trước, check-in khách, gọi món, check-out và thanh toán. Ứng dụng viết bằng .NET MAUI (C#), dữ liệu lưu trên SQL Server, giao diện song ngữ Anh và Việt.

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

- Đăng nhập cho nhân viên và quản lý chung một form, vào ca thấy màn hình quầy giống nhau. Mật khẩu lưu dạng băm PBKDF2, không lưu mật khẩu gốc. Phần quản lý (kể cả doanh thu) nằm sau tab **Quản lý**, phải đăng nhập tài khoản quản lý.
- Trang Tổng quan: sơ đồ 30 chỗ ngồi chung và 5 phòng nhóm (tự tải lại mỗi 30 giây, giữ nguyên vị trí cuộn; tạm dừng khi đang mở hộp check-in / thanh toán / hộp thoại), phiên đang mở, nhắc nhở, món bán chạy trong ngày.
- Đặt chỗ trước cho chỗ ngồi hoặc phòng nhóm: chọn ngày, giờ bắt đầu, giờ kết thúc, bấm chọn chỗ trên sơ đồ; đổi lịch, hủy lịch, check-in từ lịch đặt. Hệ thống chặn trùng giờ và quá sức chứa.
- Check-in khách đến thẳng (khách thành viên hoặc khách vãng lai).
- Gọi món cho chỗ đang có khách: chọn món theo loại, số lượng, ghi chú; món được cộng vào hóa đơn đang mở của phiên.
- Tìm khách theo số điện thoại: khách cũ hiện tên, khách mới tự tạo khi lưu.
- Đổi ngôn ngữ Anh / Việt ở mọi trang.

**Mới trong bản UPD1.1**

- Check-out & thanh toán: xem hóa đơn tạm tính (tiền chỗ + tiền món, tự trừ giờ gói thành viên), chọn tiền mặt / chuyển khoản / thẻ, tính tiền thối, áp mã voucher; lưu phiếu thanh toán ra file `.txt` trong `Documents\StudyCafe\HoaDon`. Mở từ nút "Check-out & thanh toán", nút "Check-out" ở bảng Phiên đang mở, hoặc bấm vào chỗ đang có khách.
- Đặt chỗ: chọn giờ kết thúc theo bước 30 phút; giờ mở cửa đọc từ bảng `CaLam`; đặt trước tối đa 14 ngày; phòng nhóm tự chọn sẵn phòng nhỏ nhất vừa đủ và cảnh báo khi nhóm nhỏ giữ phòng lớn.
- Lịch quá 15 phút giữ chỗ mà khách chưa đến tự chuyển thành "Không đến" và trả chỗ cho người khác.
- Check-in lịch đặt khi chỗ đó vẫn còn người ngồi: chọn chuyển khách sang một chỗ trống khác cùng loại.
- Một khách (cùng SĐT) không giữ được hai chỗ trùng giờ; đổi lịch không đổi được sang khách khác.
- Check-in khách vãng lai vào chỗ có lịch đặt sau trong ngày thì app nhắc giờ phải trả chỗ và không nhận giờ về muộn hơn lịch đó; thẻ Nhắc nhở báo khi chỗ sắp có khách đặt mà người cũ chưa về.
- Hộp thoại lỗi đăng nhập là hộp thoại khóa: form đăng nhập giữ nguyên phía sau, nút X của cửa sổ và Alt+F4 không có tác dụng cho tới khi bấm OK.

**Mới trong bản UPD1.2 – Giai đoạn A**

- Form đặt chỗ và check-in luôn hiện cả ô Họ tên (trên) và SĐT (dưới). Gõ SĐT của khách cũ thì tự điền tên và hiện "Khách cũ".
- Chọn ngày đặt bằng hàng 7 nút (T2 16/12, T3 17/12…), vẫn giữ ô chọn lịch cho ngày xa hơn (tối đa 14 ngày).
- Thêm Phòng 4 (2 người) và Phòng 5 (8 người). Ô phòng trên sơ đồ cao hơn, ghi tên, sức chứa, giá, trạng thái và người đặt + giờ. Dashboard có thêm bảng "Phòng hôm nay".
- Đặt ghế không hỏi số người (mỗi chỗ 1 người); đặt phòng hỏi số người trước rồi mới chọn phòng vừa đủ.
- Hết chỗ thì gợi ý tối đa 3 giờ trống gần nhất (trong ±3 giờ), bấm vào là điền sẵn form.
- Chống giật: Dashboard tự tải lại mỗi 30 giây và giữ vị trí cuộn; các truy vấn chạy song song; ô SĐT và ô số người chờ 300 ms ngừng gõ mới tra database; chọn chỗ ở trang Order và đổi ngày xem lịch chỉ vẽ lại phần liên quan; thực đơn được giữ tạm 30 giây. Thời gian tải từng trang ghi ra cửa sổ Output của Visual Studio (dòng `[Perf]`). Muốn đo độ mượt thật thì chạy cấu hình **Release**, vì bản Debug của MAUI trên Windows chậm hơn nhiều.
- Sửa lỗi: `lenhcosodulieu.sql` báo `Invalid column name` trên SQL Server cài collation tiếng Việt (`Vietnamese_CI_AS`), nên check-out không chạy được trên các máy đó. Bấm đúp lại `TaoDatabase.bat` để cập nhật.

**Mới trong bản UPD1.2 – Giai đoạn B**

- Thực đơn 10 loại (Cà phê, Trà & Trà sữa, Nước giải khát, Nước tăng lực, Nước ép, Sinh tố, Đồ uống khác, Đồ ăn nhanh, Đồ ăn nhẹ, Bánh). Món có cột ảnh `Mon.HinhAnh` (tên file trong `Resources/Images`); món chưa có ảnh hiện khung chờ ảnh.
- Trang Order hiện món dạng lưới thẻ (ảnh, tên, giá, nút "+ Thêm" lớn), có nút chọn loại, ô tìm món không phân biệt dấu ("ca phe" ra "Cà phê"), sắp xếp Bán chạy (7 ngày) / Giá tăng / Giá giảm / Tên A–Z, và chip ghi chú nhanh Ít đá · Không đá · Ít đường · Không đường · Size L bên cạnh ô ghi chú tự do.
- Công tắc **Ghi vào chỗ đang ngồi / Đơn quầy**. Đơn quầy dành cho khách chỉ mua đồ: thanh toán ngay, app cấp thẻ rung (số 1–30) và hiện ở cột "Đơn đang pha" với các nút Bắt đầu pha → Xong → Đã giao. Doanh thu tuần và món bán chạy tính cả đơn quầy.
- Check-in khách đến thẳng có chọn **giờ dự kiến về** (mặc định +2 giờ, có "Chưa rõ") và nút **Xếp chỗ tự động** (chỗ chung trống đầu tiên không có lịch đặt trong 2 giờ tới). Check-in từ lịch đặt lấy giờ kết thúc của lịch.
- Bảng "Phiên đang mở" ở Dashboard có cột Giờ về, nút **+30p / +1 giờ** để gia hạn, và tô màu dòng đã quá giờ về. Gia hạn cộng thêm vào giờ về đã hẹn; khách đã quá giờ hoặc "Chưa rõ" thì cộng từ lúc bấm. Gia hạn bị chặn nếu quá giờ đóng cửa hoặc đè lên lịch đặt kế tiếp của chỗ đó.

**Mới trong bản UPD1.2 – Giai đoạn C**

- **Đăng nhập quầy bằng PIN**: form đăng nhập có nút "Đăng nhập quầy bằng PIN" → chọn thẻ nhân viên → bàn phím số, PIN 4–6 số. Nút **Khóa** trên thanh trên để đổi người mà không đăng xuất. App tự khóa sau 5 phút không ai chạm chuột / bàn phím. Sai PIN 5 lần liên tiếp thì PIN người đó bị khóa 1 phút.
- **Thông tin của tôi** (ở form đăng nhập và màn hình khóa): nhập Mã NV + PIN để xem ca tuần này, giờ làm tuần / tháng, 10 lượt chấm công gần nhất, và bấm **Vào ca / Tan ca**.
- **Khách & gói**: tìm khách theo tên (không cần gõ dấu) hoặc SĐT, thêm khách, sửa tên; xem số lần ghé, tổng tiền, gói, lịch đặt sắp tới, 10 lần ghé gần nhất.
- **Bán gói thành viên**: khách theo SĐT → gói → hình thức thanh toán. Tiền bán gói ghi thành hóa đơn loại `Goi` nên tính vào doanh thu.
- **Trang quản lý**: Nhân viên & ca (thêm / sửa / ngừng nhân viên, đặt PIN, phân ca theo tuần, giờ chấm công), Doanh thu (ngày / tuần / tháng, tách tiền chỗ, tiền món, giảm giá, đơn quầy, bán gói; món bán chạy; giờ cao điểm; biểu đồ doanh thu tuần này), Thực đơn (thêm / sửa món, giá, file ảnh, ngừng bán), Gói & KM.
- **Khuyến mãi**: theo phần trăm hoặc số tiền, áp cho tiền món / tiền chỗ / cả hóa đơn, có thể chỉ cho thành viên, theo khung giờ, theo ngày, hóa đơn tối thiểu. Hóa đơn tự áp **một** khuyến mãi giảm nhiều nhất (không cộng dồn) và hiện dòng khuyến mãi trên hóa đơn và phiếu in.

**Mới trong bản UPD1.2 – Giai đoạn D (rà soát giao diện)**

- Chuẩn cảm ứng: nút chính cao 52, nút nhỏ 44, chip 48, ô nhập 52; chú thích phụ dùng cỡ chữ 11–13; khoảng cách giữa nút 8. Nút nhỏ có viền nên luôn nhìn ra là nút. Ô số người khi đặt phòng có nút − / +.
- Danh sách trống hiện biểu tượng và câu hướng dẫn bước tiếp theo.
- Nút ghi dữ liệu (lưu, check-in, thanh toán, bán gói, gia hạn, phân ca…) mờ đi và đổi chữ thành "Đang lưu…" trong lúc chạy, không bấm hai lần được.
- Lưu thành công hiện thông báo ngắn ở cuối màn hình, tự tắt sau 2,5 giây (không phải bấm OK). Đơn quầy vẫn hiện hộp thoại vì nhân viên phải đọc số thẻ rung.
- Lỗi không lường trước không còn hiện câu kỹ thuật: mất kết nối database thì hướng dẫn kiểm tra SQL Server; lỗi khác thì "thử lại, nếu vẫn lỗi báo quản lý" kèm mã lỗi. Câu gốc ghi ra cửa sổ Output (dòng `[Error]`) khi chạy Debug.
- Ẩn các mục chưa làm: Sơ đồ chỗ & phòng, Hóa đơn (menu) và nút chuông thông báo.
- Sửa tự khóa 5 phút: trước đây không bao giờ khóa vì trang Tổng quan tự tải lại làm Windows báo "di chuột" dù chuột đứng yên. Giờ chỉ tính bấm, cuộn và gõ phím là có người dùng.

**Mới trong bản Khu Quản lý (12/2026)**

- Tab **Quản lý** trên menu quầy: đăng nhập bằng tên + mật khẩu hoặc chọn tên + PIN, chỉ tài khoản quản lý vào được. Người đang đứng quầy không đổi. "← Về quầy" hoặc khóa máy là mất quyền, vào lại phải đăng nhập lại.
- Trong khu quản lý: Doanh thu, Đơn hàng, Đối chiếu ca, Thực đơn, Nhân viên & ca, Gói & KM. Không có đặt chỗ, check-in, gọi món, check-out. "Chủ quán" đổi tên thành "Quản lý".
- **Voucher**: quản lý tạo đợt phiếu (số tiền hoặc %, số lượng 1–200, hạn dùng), app sinh mỗi phiếu một mã; chép hoặc lưu file (vào `Documents\StudyCafe\Voucher`) các mã chưa dùng; bật / tắt đợt. Lúc thanh toán (tại chỗ và mang đi) nhập mã; chỉ giảm khi mã hợp lệ. Không còn ô gõ tay số tiền giảm.
- **Đơn hàng**: xem hóa đơn đã thanh toán theo ngày và theo người thu, bấm một dòng để xem món, tiền chỗ, khuyến mãi hoặc voucher.
- **Đối chiếu ca**: mỗi (nhân viên, ca) bán bao nhiêu đơn, tiền mặt phải thu bao nhiêu; quản lý nhập tiền đầu ca và tiền đếm được, app báo Thiếu / Thừa / Đủ. Đã chốt ai thì ngày đó không đổi phân ca của người đó được nữa (lần chốt đầu trong ngày của người đó app hỏi lại trước); dòng "Chưa phân ca" cũng chốt được. Nếu số phải thu đã đổi từ lúc mở trang thì app từ chối chốt, xem lại số mới rồi chốt.


**Chưa có** (một số có đánh dấu `TODO [...]` trong code, xem [Hướng phát triển](#hướng-phát-triển))

- In hóa đơn trực tiếp ra máy in (hiện lưu thành file .txt rồi in bằng Notepad).
- Trang Sơ đồ chỗ và Hóa đơn, nút chuông thông báo (đã ẩn khỏi giao diện); thêm / sửa loại gói thành viên.

## Ảnh màn hình và cách dùng

> Bốn ảnh trong mục này chụp giao diện cũ (menu và số phòng đã khác), cần chụp lại.

### 1. Đăng nhập

![Màn hình đăng nhập](image_demo/login.png)

- Mở ứng dụng sẽ thấy form đăng nhập. Cửa sổ lúc này nhỏ, nằm giữa màn hình và không kéo giãn hay phóng to được.
- Nhập tên đăng nhập và mật khẩu (xem [Tài khoản dùng thử](#tài-khoản-dùng-thử)). Bấm biểu tượng con mắt để hiện hoặc ẩn mật khẩu.
- Nhập sai hoặc không kết nối được cơ sở dữ liệu thì một hộp thoại báo lỗi hiện ra, phải bấm OK mới đóng.
- Trang Tổng quan được tạo sẵn bên dưới form. Đăng nhập đúng thì form ẩn đi và cửa sổ mở to; bấm "Đăng xuất" thì form hiện lại. Khi chưa đăng nhập, trang bên dưới không đọc dữ liệu.
- Nút EN / VI dùng để đổi ngôn ngữ ngay tại màn hình đăng nhập.

### 2. Tổng quan

![Trang tổng quan](image_demo/tongquan.png)

- Thanh trên cùng: menu các trang, đổi ngôn ngữ, tên và ca của người đang đăng nhập, nút Khóa, nút đăng xuất. Tab Quản lý mở form đăng nhập riêng; ai cũng thấy tab này nhưng chỉ tài khoản quản lý vào được.
- Thao tác nhanh: Check-in, Order, Đặt chỗ trước, Đặt phòng nhóm, Hủy / đổi lịch, Check-out & thanh toán, Bán gói thành viên, Thêm khách.
- Thẻ chào: số chỗ Đang dùng, Trống, Đã đặt; doanh thu chỉ xem trong khu quản lý.
- Sơ đồ chỗ và phòng: xanh là đang dùng, trắng là trống, vàng là đã đặt (lịch bắt đầu trong 30 phút tới hoặc đang trong thời gian giữ chỗ). Bấm vào một chỗ để check-in, check-out, đặt trước, gọi món hoặc hủy lịch tùy trạng thái.
- Phiên đang mở: chỗ, khách, giờ vào, thời gian đã ngồi, tạm tính (tiền chỗ theo phút cộng tiền món). Nút "Order thêm" mở trang gọi món với chỗ đó chọn sẵn.
- Nhắc nhở: khách sắp đến, chỗ sắp có khách đặt mà người cũ chưa về (nút Check-out), gói thành viên sắp hết giờ hoặc hết hạn.

### 3. Đặt chỗ

![Trang đặt chỗ](image_demo/datcho.png)

Khung bên trái để tạo lịch mới:

1. Chọn loại: Chỗ ngồi (mỗi chỗ 1 người, không cần nhập số người) hoặc Phòng nhóm (nhập số người trước).
2. Chọn ngày bằng hàng 7 nút (T2 16/12, T3 17/12…) hoặc chọn trên lịch. Sau 22:30, nút hôm nay mờ đi và ngày mặc định tự chuyển sang hôm sau.
3. Chọn giờ bắt đầu và giờ kết thúc (mỗi mốc 30 phút, tới giờ đóng cửa). Chỉ nhận đặt trước tối đa 14 ngày.
4. Bấm chọn một chỗ trống trên sơ đồ. Chỗ mờ là không trống trong khung giờ đã chọn hoặc không đủ sức chứa; ô phòng ghi rõ ai đang đặt và mấy giờ. Hết chỗ thì app hiện tối đa 3 nút gợi ý giờ trống gần đó.
5. Nhập họ tên và số điện thoại khách. Gõ SĐT của khách cũ thì tên tự điền và hiện "Khách cũ"; khách mới thì giữ tên đã gõ.
6. Kiểm tra dòng tóm tắt (chỗ, ngày, giờ, tiền tạm tính) rồi bấm "Đặt chỗ".

Khung bên phải là lịch đặt theo ngày, gom theo giờ bắt đầu. Với lịch còn hiệu lực có ba nút:

- **Check-in**: nhận khách, mở phiên ngồi và hóa đơn.
- **Đổi lịch**: đưa lịch lên khung bên trái để sửa giờ, chỗ, số người, rồi bấm "Lưu thay đổi".
- **Hủy**: hủy lịch sau khi xác nhận.

### 4. Gọi món (Order)

![Trang gọi món](image_demo/order.png)

1. Chọn **Ghi vào chỗ đang ngồi** hoặc **Đơn quầy** (khách chỉ mua đồ, thanh toán ngay).
2. Ghi vào chỗ: chọn chỗ ở danh sách "Chỗ đang có khách". Chỉ chỗ đã check-in mới gọi món được.
3. Ở thực đơn: chọn loại, tìm món (không cần gõ dấu), sắp xếp, rồi bấm "+ Thêm".
4. Ở giỏ món: chỉnh số lượng, chọn ghi chú nhanh hoặc nhập ghi chú, rồi bấm "Thêm vào hóa đơn". Bên dưới hiện các món đã gọi và tổng tiền món.
5. Đơn quầy: chọn hình thức thanh toán (có thể nhập voucher), bấm "Thanh toán & phát thẻ". Đơn hiện ở "Đơn đang pha" với các nút Bắt đầu pha → Xong → Đã giao.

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
- Không bắt buộc: SQL Server Management Studio (SSMS) hoặc `sqlcmd` nếu muốn tự chạy script thay vì dùng `TaoDatabase.bat`. Chạy kiểm thử (`run-tests.ps1`) thì cần `sqlcmd`.

## Cài đặt và chạy

**Bước 1. Tải mã nguồn**

```powershell
git clone https://github.com/daiphats/StudyCafe.git
cd StudyCafe
```

**Bước 2. Tạo cơ sở dữ liệu**

Cách nhanh nhất: **bấm đúp file `TaoDatabase.bat`** ở thư mục gốc dự án. File này tự tìm `schema.sql` và `seed.sql` trong folder dự án rồi tạo database, bảng, thủ tục và dữ liệu mẫu, không cần cài SSMS hay sqlcmd. Chỉ một file duy nhất, nên có thể gửi riêng file này và để ở thư mục gốc hoặc trong `StudyCafe_Ver1`. Nếu máy chưa cài hoặc chưa bật SQL Server Express, cửa sổ sẽ báo rõ cần làm gì. Database đã có thì file giữ nguyên dữ liệu cũ, nên bấm lại nhiều lần cũng không sao.

Nếu muốn tự chạy script, chạy lần lượt bốn file trong thư mục `StudyCafe_Ver1/Database`: `schema.sql`, `seed.sql`, `lenhcosodulieu.sql`, rồi `upd1_2.sql`. Máy đã có database từ trước chỉ cần chạy `lenhcosodulieu.sql` và `upd1_2.sql` (hoặc bấm đúp lại `TaoDatabase.bat`, dữ liệu cũ giữ nguyên).

Dùng SSMS: kết nối tới `.\SQLEXPRESS`, mở từng file và bấm Execute.

Hoặc dùng dòng lệnh (giữ tham số `-I`, thiếu nó thì `upd1_2.sql` không tạo được chỉ mục):

```powershell
sqlcmd -S .\SQLEXPRESS -E -C -I -f 65001 -i StudyCafe_Ver1\Database\schema.sql
sqlcmd -S .\SQLEXPRESS -E -C -I -f 65001 -i StudyCafe_Ver1\Database\seed.sql
sqlcmd -S .\SQLEXPRESS -E -C -I -f 65001 -i StudyCafe_Ver1\Database\lenhcosodulieu.sql
sqlcmd -S .\SQLEXPRESS -E -C -I -f 65001 -i StudyCafe_Ver1\Database\upd1_2.sql
```

- `schema.sql` tạo database `StudyCafe`, các bảng và thủ tục bản đầu. Nếu database đã tồn tại, script dừng lại và không thay đổi gì.
- `seed.sql` thêm dữ liệu mẫu: 30 chỗ ngồi, 3 phòng, 8 món, 4 khách, 2 gói thành viên và 2 tài khoản. Script chỉ chạy khi database còn trống.
- `lenhcosodulieu.sql` (UPD1.1) thêm phần tính tiền và trạng thái "Không đến". Luôn chạy `upd1_2.sql` ngay sau file này. Chạy lại bao nhiêu lần cũng được, không mất dữ liệu.
- `upd1_2.sql` (UPD1.2) thêm Phòng 4 (2 người, 50.000đ/giờ) và Phòng 5 (8 người, 140.000đ/giờ), loại món và món mới, cột ảnh món, đơn quầy với thẻ rung, giờ dự kiến về và gia hạn. Chạy lại được, không mất dữ liệu; phòng và món mẫu chỉ thêm ở lần đầu, nên món hay phòng quản lý đã đổi tên không bị thêm lại.

**Bước 3. Tên SQL Server (thường không cần làm gì)**

Cả `TaoDatabase.bat` và ứng dụng tự dò SQL Server trên máy theo thứ tự: `.\SQLEXPRESS` (bản Express), `localhost` (bản Developer hoặc bản cài mặc định), `(localdb)\MSSQLLocalDB` (LocalDB đi kèm Visual Studio). Ứng dụng dùng máy chủ đầu tiên có database `StudyCafe`, đăng nhập bằng tài khoản Windows đang dùng. Danh sách này nằm trong `StudyCafe_Ver1/Database/Database.cs`.

Nếu lúc cài bạn đặt tên instance khác (ví dụ `.\ABC`), thêm tên đó vào danh sách `Servers` trong `Database.cs`, rồi tạo database bằng lệnh `cmd /c "set SC_SERVER=.\ABC&& TaoDatabase.bat"`.

**Bước 4. Chạy ứng dụng**

1. Mở `StudyCafe.slnx` bằng Visual Studio.
2. Chọn đích chạy là **Windows Machine**.
3. Bấm F5.

Hoặc chạy bằng dòng lệnh:

```powershell
dotnet build StudyCafe_Ver1\StudyCafe_Ver1.csproj -p:TargetFrameworks=net11.0-windows10.0.19041.0
dotnet run --project StudyCafe_Ver1\StudyCafe_Ver1.csproj -p:TargetFrameworks=net11.0-windows10.0.19041.0
```

## Tài khoản dùng thử

| Vai trò | Tên đăng nhập | Mật khẩu |
|---|---|---|
| Quản lý | `chuquan` | `owner@123` |
| Nhân viên | `nhanvien` | `staff@123` |

PIN quầy dùng thử: nhân viên (Kiệt, Mã NV 2) `1234`, quản lý (Minh, Mã NV 1) `9999`. Quản lý đổi PIN ở trang Nhân viên & ca.

Đây chỉ là tài khoản và PIN để thử, hãy đổi trước khi dùng thật (xem [Lưu ý bảo mật](#lưu-ý-bảo-mật)).

## Quy tắc nghiệp vụ

Phần lớn quy tắc về đặt chỗ, tiền và quyền được kiểm tra trong thủ tục SQL nên đúng cả khi nhiều máy thao tác cùng lúc; các gợi ý và kiểm tra nhập liệu trên form nằm ở ứng dụng.

**Đặt chỗ**

- Giờ nhận đặt: từ ca sớm nhất đến ca muộn nhất trong bảng `CaLam` (mặc định 07:00 đến 23:00), giờ bắt đầu và kết thúc theo mốc 30 phút, trong cùng ngày. Đặt trước tối đa 14 ngày.
- Một khách (cùng SĐT) không giữ hai chỗ trùng giờ.
- Không đặt giờ đã qua.
- Không đặt đè lên khách đang ngồi: giờ bắt đầu phải sau thời điểm hiện tại ít nhất 30 phút và không trước giờ khách dự kiến về.
- Hai lịch trên cùng một chỗ bị coi là trùng khi `bắt đầu mới < kết thúc cũ` và `kết thúc mới > bắt đầu cũ`. Lịch nối đuôi nhau (ví dụ 9:00–10:00 và 10:00–11:00) vẫn hợp lệ.
- Số người không vượt quá sức chứa của chỗ hoặc phòng.
- Số điện thoại khách gồm ít nhất 8 chữ số. Số chưa có trong hệ thống thì phải nhập họ tên để tạo khách mới.
- Chỉ đổi hoặc hủy được lịch đang ở trạng thái "Đã đặt". Đổi lịch không đổi được khách; muốn đổi khách thì hủy rồi đặt lịch mới.
- Phòng nhóm: app chọn sẵn phòng nhỏ nhất đủ chỗ và nhắc khi nhóm nhỏ chọn phòng lớn hơn cần thiết.
- Đặt ghế chung luôn là 1 người, không hỏi số người. Đặt phòng phải nhập số người trước, rồi mới chọn được phòng.
- Không còn chỗ trong khung giờ đã chọn: app thử các mốc 30 phút trong vòng 3 giờ trước và sau (giữ nguyên thời lượng) và gợi ý tối đa 3 lựa chọn gần nhất. Nhóm đông hơn phòng lớn nhất thì app báo sức chứa và nhắc chia nhóm, không gợi ý giờ khác.

**Check-in**

- Khách đã đặt: check-in được từ 30 phút trước giờ đặt đến 15 phút sau giờ đặt. Quá 15 phút mà chưa đến thì lịch thành "Không đến" và chỗ được trả lại; khách đến muộn hơn thì check-in như khách đến thẳng.
- Chỗ đã đặt vẫn còn người ngồi lúc khách đặt tới: chuyển khách đặt sang chỗ trống khác cùng loại, đủ sức chứa.
- Khách đến thẳng: chọn chỗ đang trống; không nhận vào chỗ có lịch đặt bắt đầu trong 30 phút tới hoặc đang trong 15 phút giữ chỗ. Chỗ có lịch đặt muộn hơn trong ngày thì app nhắc giờ khách phải trả chỗ; hẹn về muộn hơn giờ đó bị từ chối, chọn "Chưa rõ" thì vẫn vào được.
- Khách đến thẳng có tên thì phải có SĐT; không có SĐT thì để trống cả tên (khách vãng lai).
- Mỗi chỗ chỉ có tối đa một phiên đang mở.
- Chỉ check-in trong giờ mở cửa.
- Khách đến sớm không vào được chỗ còn đang giữ cho lịch khác; có thể chuyển sang chỗ trống khác.
- Check-in tạo một phiên ngồi và một hóa đơn trống.

**Gọi món**

- Chỉ gọi món cho chỗ đã check-in. Lịch đặt chưa check-in thì chưa gọi món được.
- Cả giỏ món được lưu trong một giao dịch: lỗi ở bất kỳ món nào thì không món nào được lưu.

**Tính tiền và check-out**

- Giá giờ: chỗ ngồi chung 20.000đ/giờ; phòng 50.000đ, 80.000đ, 110.000đ, 140.000đ, 160.000đ/giờ (giá đổi được trong bảng `ChoNgoi`).
- Ngồi tới 30 phút tính 30 phút; sau đó làm tròn lên mỗi 30 phút, mỗi mốc cho 5 phút ân hạn (ví dụ 1 giờ 04 phút tính 1 giờ, 1 giờ 06 phút tính 1 giờ 30). Quy tắc nằm ở `dbo.fn_sophuttinhtien` (SQL) và `Billing.ChargedMinutes` (`Business/Models.cs`), hai chỗ phải luôn giống nhau.
- Gói thành viên còn hạn chỉ áp dụng cho chỗ ngồi chung: gói theo ngày miễn tiền chỗ; gói theo giờ trừ giờ trong gói trước, thiếu bao nhiêu thì tính tiền phần thiếu. Khách có nhiều gói giờ thì dùng gói đủ giờ cho cả phiên trước, rồi tới gói sắp hết hạn. Khách có gói theo ngày chỉ ngồi một chỗ chung một lúc; người đi cùng check-in như khách vãng lai.
- Số tiền luôn do database tính. Nếu từ lúc xem hóa đơn đến lúc bấm thanh toán số tiền đã đổi (qua mốc giờ mới hoặc có món mới) thì bị từ chối, phải xem lại. Một phiên không thanh toán được hai lần.
- Không gõ tay số tiền giảm được, kể cả quản lý (`sp_chothoadon` từ chối `@giamgia` khác 0). Giảm giá ngoài khuyến mãi phải có mã voucher.
- Voucher: một mã dùng một lần, trừ trên cả hóa đơn (tiền chỗ + tiền món), không vượt hóa đơn, phần dư không hoàn lại. Đợt đã tắt hoặc ngoài hạn thì mã bị từ chối. Không dùng cho bán gói. Mã chỉ bị gạch khi thanh toán thành công và giảm được tiền (đơn 0đ thì mã còn nguyên). Khuyến mãi hết giờ trong lúc đang chọn thì voucher được trừ.
- Số nhập vào: số lượng và phần trăm chỉ nhận chữ số; ô tiền của voucher, khuyến mãi, đối chiếu ca nhận `20000` hoặc `20.000`, từ chối số lẻ như `7.5`.
- Giỏ món lấy giá mới mỗi lần trang tải lại; món ngừng bán tự rời giỏ, có thông báo.
- Hình thức thanh toán: tiền mặt, chuyển khoản, thẻ.
- Đơn quầy không tự áp khuyến mãi, chỉ giảm bằng voucher.
- Khuyến mãi: database chọn **một** khuyến mãi hợp lệ giảm nhiều nhất (đang bật, đúng ngày và khung giờ, đủ hóa đơn tối thiểu, khách có gói còn hạn nếu chỉ cho thành viên). Mỗi hóa đơn chỉ một loại giảm: khuyến mãi **hoặc** voucher; có cả hai thì app chọn sẵn cái giảm nhiều hơn, khách đổi được. Cùng một hàm `fn_khuyenmai` / `fn_phieu` dùng cho xem trước và chốt hóa đơn nên số tiền luôn khớp. `HoaDon.GiamGia` lưu số đã giảm, `HoaDon.TienKM` lưu riêng phần khuyến mãi.

**Nhân viên, PIN và gói**

- Thủ tục của quản lý (nhân viên, PIN, phân ca, thực đơn, khuyến mãi, voucher, chốt ca) tự kiểm tra người gọi là quản lý đang hoạt động; nhân viên gọi sẽ bị từ chối. Quản lý không tự ngừng hoặc hạ quyền tài khoản của mình.
- Đối chiếu ca: đơn của một nhân viên tính vào ca được phân có giờ bắt đầu gần nhất trước giờ bán (trước ca đầu thì vào ca đầu); không được phân ca thì vẫn hiện ở dòng "Chưa phân ca". Mỗi người giữ tiền riêng; chỉ đối chiếu tiền mặt. Kết quả = tiền đếm được − (tiền đầu ca + tiền mặt bán được). Đã chốt thì khóa phân ca của (người, ngày) đó; chưa có nút hủy chốt, nhưng chốt lại số tiền thì được. Dòng "Chưa phân ca" chốt thẳng được (lưu với ca 0).
- PIN băm PBKDF2 như mật khẩu. Sai PIN hoặc sai mật khẩu 5 lần liên tiếp thì khóa 1 phút (đếm trong database, hai bộ đếm riêng). Quản lý mở khóa quầy bằng PIN cũng chỉ vào màn hình quầy; vào khu quản lý phải đăng nhập ở tab Quản lý.
- Mỗi nhân viên chỉ có một lượt chấm công đang mở: vào ca hai lần hoặc tan ca khi chưa vào ca bị từ chối.
- Nhân viên đã ngừng không thao tác được ở quầy. Người quên tan ca được quản lý chốt giờ ra ở trang Nhân viên & ca; cho nghỉ thì lượt đang mở tự chốt.
- Bán gói: bắt đầu hôm nay, hết hạn sau số ngày của gói, số giờ còn lại bằng số giờ của gói (gói theo ngày không có giờ). Tiền gói ghi vào `HoaDon` loại `Goi` (đã thanh toán) để báo cáo doanh thu chỉ cần cộng một bảng.

## Cơ sở dữ liệu

Cơ sở dữ liệu gồm 19 bảng: 14 bảng theo ERD của nhóm và 5 bảng thêm ở các bản sau.

| Bảng | Nội dung |
|---|---|
| `VaiTro`, `NhanVien` | Vai trò và tài khoản nhân viên |
| `CaLam`, `PhanCa` | Ca làm và phân ca theo ngày |
| `KhachHang` | Khách, số điện thoại không trùng |
| `ChoNgoi` | Chỗ ngồi chung (`Cho`) và phòng nhóm (`Phong`), sức chứa, giá giờ |
| `DatCho` | Lịch đặt, trạng thái `DaDat` / `DaNhan` / `DaHuy` / `KhongDen` |
| `PhienSuDung` | Phiên ngồi, trạng thái `DangDung` / `DaDong` |
| `HoaDon` | Hóa đơn của phiên, đơn quầy hoặc bán gói, trạng thái `Mo` / `DaTT` |
| `LoaiMon`, `Mon`, `ChiTietHoaDon` | Thực đơn và các món đã gọi |
| `GoiThanhVien`, `DangKyGoi` | Gói thành viên và gói khách đã mua |
| `ChamCong` | Giờ vào ca, tan ca |
| `KhuyenMai` | Khuyến mãi |
| `LoPhieu`, `Phieu` | Đợt voucher và từng mã |
| `DoiChieuCa` | Kết quả đối chiếu tiền mặt theo ca |

Thủ tục lưu trữ:

| Thủ tục | Việc làm |
|---|---|
| `sp_LayKhach` | Tìm khách theo số điện thoại, chưa có thì tạo mới |
| `sp_DatCho` | Tạo lịch đặt mới hoặc đổi lịch, kiểm tra trùng giờ và sức chứa |
| `sp_HuyDat` | Hủy lịch đặt |
| `sp_CheckIn` | Check-in từ lịch đặt hoặc khách đến thẳng, tạo phiên và hóa đơn; chuyển sang chỗ khác khi chỗ đặt còn người (`@MaChoMoi`) |
| `sp_capnhatkhongden` | Lịch quá 15 phút giữ chỗ mà khách chưa đến thành `KhongDen` |
| `fn_sophuttinhtien`, `fn_tinhtien` | Số phút tính tiền và bảng tính tiền của một phiên (dùng chung cho xem trước và chốt) |
| `sp_xemhoadon` | Xem hóa đơn tạm tính, không ghi gì |
| `sp_chothoadon` | Chốt hóa đơn: tính lại tiền, áp khuyến mãi hoặc voucher, trừ giờ gói, đóng hóa đơn và phiên, trả chỗ |
| `fn_khuyenmai` | Chọn khuyến mãi giảm nhiều nhất cho một phiên (UPD1.2 C) |
| `sp_ghinhanpin`, `sp_ghinhanmatkhau`, `sp_vaoca`, `sp_tanca` | Đếm sai PIN, sai mật khẩu / khóa 1 phút; vào ca, tan ca (bảng `ChamCong`) |
| `sp_themkhach`, `sp_suakhach`, `sp_bangoi` | Thêm khách, sửa tên khách, bán gói |
| `sp_luunhanvien`, `sp_datpin`, `sp_phanca`, `sp_luumon`, `sp_luukhuyenmai` | Việc của quản lý, kiểm tra quyền qua `sp_kiemtrachuquan` |
| `sp_taophieu`, `sp_batlophieu` | Tạo đợt voucher, bật / tắt đợt (quản lý) |
| `fn_phieu`, `sp_xemphieu` | Kiểm tra một mã và tính số giảm (chưa gạch mã) |
| `fn_donca`, `sp_doichieuca` | Xếp đơn vào ca; chốt tiền mặt của một ca (quản lý) |
| `sp_taodonquay`, `sp_doitrangthaipha` | Tạo đơn quầy, cấp thẻ rung; chuyển bước pha chế |
| `sp_giahan` | Gia hạn giờ cho phiên đang mở |
| `sp_chottanca` | Quản lý chốt giờ ra cho người quên tan ca |
| `sp_kiemtranhanvien` | Chặn nhân viên đã ngừng thao tác ở quầy |

`sp_DatCho`, `sp_CheckIn` và `sp_HuyDat` có bản cũ trong `schema.sql`; bản đang dùng là bản trong `upd1_2.sql` (ghi đè).

Bản UPD1.2 thêm bảng `ChamCong` (chấm công) và `KhuyenMai`, cột `NhanVien.PinHash`, `HoaDon.MaKM`, `HoaDon.TienKM`, `DangKyGoi.MaHD`. Bản Khu Quản lý thêm bảng `LoPhieu`, `Phieu` (voucher) và `DoiChieuCa`.

Đã có database từ trước thì chạy lại `TaoDatabase.bat` (hoặc `upd1_2.sql`) trước khi mở bản app mới, nếu không trang Order, Check-out và Gói & KM sẽ báo lỗi.

Các thủ tục báo lỗi bằng mã 50001 đến 50048 (50046 khách có gói theo ngày đang ngồi chỗ khác, 50047 tên món đã có, 50048 khách đang ngồi nhiều chỗ nên chưa bán gói theo ngày được, 50034 mã voucher không tồn tại, 50035 đã dùng, 50036 hết hạn / chưa tới ngày / đã tắt, 50037 ngày đã chốt tiền nên không đổi phân ca, 50038 số phải thu đã đổi từ lúc mở trang, 50039 mật khẩu đang bị khóa, 50040 đặt ngoài giờ mở cửa, 50041 nhân viên đã ngừng, 50043 giờ đặt không đúng mốc 30 phút, 50044 check-in ngoài giờ mở cửa). Ứng dụng dịch các mã này sang câu thông báo tiếng Anh hoặc tiếng Việt trong hàm `Db.Describe` (`Business/Db.cs`). Danh sách mã lỗi có ở đầu phần thủ tục trong `schema.sql` (50001–50011) và trong phần chú thích của `lenhcosodulieu.sql` (50012–50016 ở đầu file, 50017–50019 ở phần đặt chỗ đợt 1) và trong `upd1_2.sql` (50020 gia hạn quá giờ đóng cửa, 50021 gia hạn đè lịch đặt kế tiếp, 50042 khách vãng lai hẹn về muộn hơn lịch kế tiếp, 50022 hết thẻ rung, 50023 đơn rỗng, 50024 món ngừng bán, 50025 sai bước pha chế, 50026 chỉ chủ quán, 50027 PIN đang bị khóa, 50028 đã vào ca, 50029 chưa vào ca, 50030 trùng SĐT khách, 50031 trùng tên đăng nhập, 50032 tự ngừng tài khoản của mình, 50033 dữ liệu nhập không hợp lệ).

Muốn tạo lại database từ đầu (sẽ mất toàn bộ dữ liệu):

```sql
ALTER DATABASE StudyCafe SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE StudyCafe;
```

Sau đó bấm đúp lại `TaoDatabase.bat` (hoặc chạy lại `schema.sql`, `seed.sql`, `lenhcosodulieu.sql`, `upd1_2.sql`).

## Cấu trúc thư mục

```
StudyCafe/
├── README.md
├── StudyCafe.slnx                 Solution, mở bằng Visual Studio
├── TaoDatabase.bat                Bấm đúp để tạo database trên máy mới
├── NGUON_ANH.md                   Nguồn, tác giả và giấy phép của ảnh trong ứng dụng
├── image_demo/                    Ảnh màn hình dùng trong README
├── PROMPT_UPD1.2.md               Đề bài của bản UPD1.2
├── checks/RulesCheck/             Kiểm tra các luật C# thuần
└── StudyCafe_Ver1/
    ├── App.xaml.cs                Khởi động app, form đăng nhập đè lên Dashboard, khóa cỡ cửa sổ, tự khóa quầy sau 5 phút
    ├── AppShell.xaml.cs           Khai báo các trang: Tổng quan, Đặt chỗ, Order, Khách, các trang quản lý
    ├── MauiProgram.cs             Đăng ký font
    ├── Business/                  Lớp 2 – nghiệp vụ
    │   ├── Db.cs                  Toàn bộ câu SQL, lời gọi thủ tục, dịch mã lỗi, kiểm tra mật khẩu
    │   ├── Models.cs              Các kiểu dữ liệu hiển thị, quy tắc tính giờ (Billing)
    │   ├── Rules.cs               Luật C# thuần: đọc số nhập, chọn voucher / khuyến mãi, giỏ món
    │   └── AppState.cs            Ngôn ngữ, người đứng quầy, quản lý đang mở khu quản lý, định dạng tiền và thời gian
    ├── Database/                  Lớp 1 – truy cập dữ liệu và script SQL
    │   ├── Database.cs            Kết nối SQL Server (tự dò máy chủ), tham số, transaction
    │   ├── schema.sql             Tạo database, bảng, thủ tục bản đầu
    │   ├── seed.sql               Dữ liệu mẫu và tài khoản dùng thử
    │   ├── lenhcosodulieu.sql     UPD1.1: tính tiền chỗ, lịch không đến (chạy lại nhiều lần được)
    │   ├── upd1_2.sql             UPD1.2: phòng nhóm, thực đơn, đơn quầy, gia hạn, PIN, chấm công, gói, khuyến mãi, voucher, đối chiếu ca (chạy lại nhiều lần được)
    │   ├── baseline.sql           Câu SELECT ghi số doanh thu theo ngày, để so trước / sau khi cập nhật
    │   ├── test.sql               Kiểm tra quy tắc đặt chỗ, check-in, check-out
    │   ├── run-tests.ps1          Chạy kiểm tra trên một database tạm
    │   ├── test-rerun-*.sql       Kiểm tra chạy lại bản nâng cấp (run-tests.ps1 tự gọi)
    │   └── test-race.ps1          Kiểm tra chốt ca và đổi ca cùng lúc (database tạm)
    ├── Frontend/                  Lớp 3 – giao diện
    │   ├── AppHeader.cs           Lớp AppPage: thanh trên dùng chung, tải lại dữ liệu, điều hướng
    │   ├── Theme.cs               Màu, font, icon và các hàm tạo nút, thẻ, ô nhập
    │   ├── FormParts.cs           Sơ đồ chọn chỗ và ô nhập khách dùng chung
    │   ├── LoginPage.cs           Form đăng nhập
    │   ├── DashboardPage.cs       Trang Tổng quan
    │   ├── BookingsPage.cs        Trang Đặt chỗ
    │   ├── CheckInPage.cs         Hộp check-in khách đến thẳng
    │   ├── OrderPage.cs           Trang gọi món
    │   ├── CheckoutPage.cs        Hộp check-out & thanh toán, phiếu thanh toán (UPD1.1)
    │   ├── LockPage.cs            Màn hình khóa quầy: chọn nhân viên + PIN (UPD1.2 C)
    │   ├── PinPicker.cs           Chọn tên + bàn phím PIN, dùng ở màn hình khóa và form quản lý
    │   ├── ManagerLoginPage.cs    Form đăng nhập vào khu quản lý
    │   ├── VoucherBox.cs          Mục Voucher lúc thanh toán
    │   ├── MyInfoPage.cs          Thông tin của tôi: ca, giờ làm, vào ca / tan ca
    │   ├── CustomersPage.cs       Trang Khách & gói
    │   ├── SellPlanPage.cs        Hộp bán gói thành viên
    │   ├── StaffPage.cs           Nhân viên & ca (quản lý)
    │   ├── ReportsPage.cs         Doanh thu & thống kê (quản lý)
    │   ├── OrdersAdminPage.cs     Đơn hàng theo ngày (quản lý)
    │   ├── ShiftCashPage.cs       Đối chiếu ca (quản lý)
    │   ├── MenuAdminPage.cs       Quản lý thực đơn (quản lý)
    │   ├── PromosPage.cs          Gói & khuyến mãi (quản lý)
    │   ├── VoucherAdmin.cs        Thẻ Voucher trong trang Gói & KM
    │   └── Dialogs.cs             Hộp thoại khóa: chặn đóng cửa sổ khi đang báo lỗi (UPD1.1)
    ├── Platforms/                 Mã riêng cho từng nền tảng (Windows/WindowCloseButton.cs: làm mờ nút X)
    └── Resources/                 Font, icon, ảnh, style
```

Giao diện chỉ gọi hàm trong `Db.cs`, không viết câu SQL; `Db.cs` chỉ đi qua `Database.cs` để chạm tới SQL Server.

Mọi trang chính sau đăng nhập (không tính các hộp như Check-in, Check-out, Bán gói) kế thừa `AppPage` và chỉ cần viết hàm `BuildBodyAsync()`. Để giao diện đồng bộ, trang mới chỉ dùng các hàm trong `Theme.cs` (`CardBox`, `PrimaryButton`, `Field`, `Chip`...) và chữ song ngữ qua `AppState.L("English", "Tiếng Việt")`, không khai báo màu hay font riêng.

## Kiểm thử

Kiểm tra các quy tắc đặt chỗ và check-in trên một database tạm tên `StudyCafe_Test`. Script tự tạo database tạm, chạy kiểm tra rồi xóa đi; database `StudyCafe` thật không bị đụng tới.

```powershell
powershell -ExecutionPolicy Bypass -File StudyCafe_Ver1\Database\run-tests.ps1
```

Kết quả đúng in ra dòng `ALL TESTS PASSED`, rồi `RERUN OK` (chạy lại bản nâng cấp không thêm lại món, phòng đã đổi tên). Lưu ý: nhóm kiểm tra gia hạn giờ cần giờ đóng cửa còn ở phía trước, nên chạy sát nửa đêm (sau khoảng 23:00) có thể báo lỗi 50020 dù mã không sai.

Hai máy quản lý chốt ca và đổi ca cùng lúc cần nhiều phiên SQL nên kiểm tra riêng (tạo rồi xóa database `StudyCafe_Race`, đúng thì in `RACE OK`):

```powershell
powershell -ExecutionPolicy Bypass -File StudyCafe_Ver1\Database\test-race.ps1
```

Luật thuần C# của app (đọc số nhập, chọn voucher hay khuyến mãi, giỏ lấy giá mới) kiểm tra riêng, đúng thì in `RULES OK`:

```powershell
dotnet run --project checks/RulesCheck
```

`run-tests.ps1` kiểm tra các trường hợp sau:

- Đặt trùng giờ bị từ chối; đặt nối đuôi được chấp nhận.
- Đổi lịch không bị coi là trùng với chính nó.
- Đặt quá sức chứa bị từ chối.
- Check-in lịch của ngày mai bị từ chối.
- Check-in hai lần vào cùng một chỗ bị từ chối.
- Khu Quản lý: không giảm tay được; voucher đúng số, dùng lại / sai mã / hết hạn / đợt tắt bị từ chối, bị từ chối thì mã còn nguyên; đơn được xếp đúng ca, đơn không có ca không bị mất; chốt ca đúng tiền mặt; nhân viên gọi thủ tục của quản lý bị từ chối.
- Hủy một lịch hai lần bị từ chối.
- Đặt chỗ: cùng khách đặt trùng giờ bị từ chối; đổi lịch sang khách khác bị từ chối; đặt quá 14 ngày bị từ chối; lịch quá giờ giữ chỗ thành "Không đến"; check-in chuyển sang chỗ khác khi chỗ đặt còn người.
- Check-out: tính tối thiểu 30 phút; số tiền đổi so với lúc xem thì bị từ chối; thanh toán hai lần bị từ chối; trừ đúng giờ gói thành viên.
- UPD1.2: có đủ 5 phòng, Phòng 4 và Phòng 5 đúng sức chứa và giá.
- UPD1.2 B: mỗi loại món mới có ít nhất 4 món; đơn quầy cấp thẻ 1, 2…; sai tổng tiền, đơn rỗng, sai bước pha bị từ chối; giao xong thì thẻ được dùng lại; hết 30 thẻ bị từ chối; check-in lưu giờ dự kiến về; khách vãng lai hẹn về muộn hơn lịch kế tiếp bị từ chối; gia hạn đè lịch kế tiếp hoặc quá giờ đóng cửa bị từ chối; gia hạn phiên từ lịch đặt kéo dài luôn lịch đó; khách quá giờ thì gia hạn tính từ lúc bấm.
- UPD1.2 C: có PIN dùng thử; sai PIN hoặc mật khẩu 5 lần thì khóa, lúc khóa nhập đúng cũng bị từ chối; vào ca hai lần và tan ca khi chưa vào ca bị từ chối; thêm khách trùng SĐT bị từ chối; nhân viên sửa thực đơn bị từ chối; chủ quán tự ngừng tài khoản bị từ chối; bán gói tạo đúng đăng ký (60 ngày, 20 giờ) và hóa đơn loại `Goi`, sai giá bị từ chối; khuyến mãi chọn đúng một cái giảm nhiều nhất (không cộng dồn, bỏ qua khuyến mãi ngoài giờ, chưa đủ hóa đơn tối thiểu, chỉ thành viên, đang tắt); chốt hóa đơn lưu đúng khuyến mãi, giảm tay bị từ chối; khuyến mãi ngoài khung giờ không áp dụng.
- Sửa 30/12: chỗ đang giữ cho lịch khác thì khách đến sớm không vào được; giờ đặt lẻ mốc 30 phút và check-in ngoài giờ mở cửa bị từ chối; nhân viên đã ngừng không đặt, hủy, gia hạn, pha chế, thêm hay sửa khách được; phút ngồi không bị dư 1 phút; quản lý chốt giờ ra cho người quên tan ca, cho nghỉ thì lượt chấm công đang mở tự chốt.

Script cần `sqlcmd` (đi kèm SSMS hoặc cài riêng). Nếu SQL Server không phải `.\SQLEXPRESS`, thêm tham số `-Server <tên máy chủ>`.

### Bảng kiểm tra nghiệp vụ (UPD1.2 D)

Chạy tay trên app, cả tiếng Việt và tiếng Anh. Cột cuối ghi lần thử gần nhất; sau mỗi lần sửa giao diện nên thử lại cả bảng.

| Nghiệp vụ | Các bước | Kết quả mong đợi | Đã kiểm tra |
|---|---|---|---|
| Đăng nhập | Nhập `nhanvien` / `staff@123`, bấm Đăng nhập; thử sai mật khẩu | Đúng: vào Tổng quan, menu quầy có tab Quản lý, không có số doanh thu. Sai: hộp thoại báo lỗi, giữ tên đăng nhập, xóa mật khẩu | Có (UPD1.1; UPD1.2 D thử lại bằng tài khoản chủ quán, bản EN) |
| PIN quầy | Đăng nhập quầy bằng PIN → chọn Kiệt → 1234; thử PIN sai | Đúng: vào làm việc. Sai: báo sai PIN; sai 5 lần thì khóa 1 phút | Có (UPD1.2 C, D) |
| Đổi người không đăng xuất | Bấm Khóa → chọn Minh → 9999 | Đang ở quầy thì ở nguyên trang (menu quầy); đang ở khu quản lý thì về Tổng quan | Có (UPD1.2 C, D) |
| Tự khóa | Đăng nhập, để yên 5 phút | Màn hình khóa hiện lại | Có (UPD1.2 D, 18/12: khóa sau 5 phút) |
| Đặt chỗ | Đặt chỗ → chọn ngày, giờ, chỗ → nhập SĐT, tên → Đặt chỗ; thử đặt trùng giờ | Lịch hiện ở danh sách, thông báo "Đã lưu lịch" tự tắt; trùng giờ bị từ chối và gợi ý giờ trống | Có (UPD1.2 A; D: thông báo tự tắt, khách trùng giờ bị từ chối) |
| Đặt phòng | Chọn Phòng nhóm → nhập số người (hoặc − / +) → chọn phòng | Chỉ phòng đủ sức chứa bấm được; nhóm nhỏ chọn phòng lớn thì app nhắc | Có (UPD1.2 A; nút − / + ở D) |
| Đổi / hủy lịch | Ở danh sách lịch bấm Đổi lịch hoặc Hủy | Hủy có bước xác nhận; lịch đổi trạng thái | Có (UPD1.2 A) |
| Check-in từ lịch đặt | Bấm Check-in ở lịch trong khung 30 phút trước đến 15 phút sau giờ đặt | Chỗ thành Đang dùng; chỗ còn người thì app đề nghị chuyển chỗ khác | Có (UPD1.1) |
| Check-in khách đến thẳng | Tổng quan → Check-in → Xếp chỗ tự động hoặc chọn chỗ → chọn giờ về → Check-in · tên chỗ | Phiên mới ở bảng "Phiên đang mở" có giờ về | Có (UPD1.2 B) |
| Order tại chỗ | Order → chọn chỗ → + Thêm món, ghi chú nhanh → Thêm vào hóa đơn | Món hiện ở hóa đơn của chỗ; món ngừng bán bị từ chối | Có (UPD1.2 B) |
| Đơn quầy | Order → Đơn quầy → chọn món, hình thức → Thanh toán & phát thẻ → xác nhận đã thu tiền → Bắt đầu pha → Xong → Đã giao | Cấp thẻ rung 1–30; thẻ được dùng lại sau khi giao | Có (UPD1.2 B) |
| Gia hạn | Ở bảng "Phiên đang mở" bấm +30p / +1 giờ | Giờ về tăng; quá giờ đóng cửa hoặc đè lịch kế tiếp thì báo lỗi | Có (UPD1.2 B) |
| Check-out | Bấm Check-out → xem hóa đơn (khuyến mãi tự áp) → chọn hình thức → Thanh toán → Lưu hóa đơn (.txt) | Số tiền khớp phiếu; không có ô giảm tay; chỗ được trả | Có (UPD1.2 C) |
| Thêm khách | Khách & gói → + Thêm khách → tên, SĐT → Thêm khách | Khách mới được chọn; SĐT trùng bị từ chối | Có (UPD1.2 C) |
| Bán gói | Khách & gói → Bán gói (hoặc nút ở Tổng quan; chỉ ở quầy) → SĐT, gói, hình thức → Bán | Có bước xác nhận; thông báo "Đã bán gói …, hết hạn …" tự tắt; gói hiện "Còn hạn"; tiền vào Doanh thu | Có (UPD1.2 C); thông báo tự tắt **chưa** |
| Vào ca / tan ca | Thông tin của tôi → Mã NV 2 + PIN 1234 → Vào ca → Tan ca | Hiện "Đang trong ca từ …"; giờ làm tuần / tháng tăng | Vào ca có (UPD1.2 C); tan ca **chưa** |
| Nhân viên & ca (quản lý) | Thêm / sửa nhân viên, Đặt PIN, bấm ô ca trong lưới tuần | Ô ca đổi màu xanh; quản lý không tự ngừng được tài khoản mình | Có (UPD1.2 C; D: phân ca hiện "Đã lưu") |
| Thực đơn (quản lý) | Sửa giá một món → Lưu; đặt Ngừng bán | Giá mới hiện ở Order; món ngừng bán không gọi được | Có (UPD1.2 C) |
| Khuyến mãi (quản lý) | Gói & KM → + Thêm khuyến mãi → chọn kiểu, giá trị, khung giờ → Lưu; Bật / Tắt | Hóa đơn hợp lệ tự trừ một khuyến mãi lớn nhất | Có (UPD1.2 C) |
| Doanh thu (quản lý) | Doanh thu → Ngày / Tuần / Tháng, ◀ ▶ | Các ô cộng đúng Tổng thu; có món bán chạy và giờ cao điểm | Có (UPD1.2 C) |
| Vào khu quản lý | Bấm Quản lý → thử tài khoản nhân viên; rồi quản lý bằng mật khẩu, lần khác bằng PIN; Về quầy → bấm Quản lý lại | Nhân viên bị từ chối; quản lý vào Doanh thu; vào lại phải đăng nhập | Một phần (22/12): PIN quản lý vào được, thẻ PIN chỉ hiện quản lý, vào lại phải đăng nhập, khóa máy thì về quầy. **Chưa**: đăng nhập bằng mật khẩu |
| Tạo voucher (quản lý) | Gói & KM → Tạo đợt voucher → 5 phiếu 20.000đ; thử số lượng 0 | Ra 5 mã khác nhau, "đã dùng 0/5"; 0 bị chặn | Có (22/12): 5 mã, số lượng 0 bị chặn. **Chưa**: chép mã, lưu file, tắt đợt trên app |
| Dùng voucher | Thanh toán đơn mang đi / check-out với mã; nhập lại mã vừa dùng | Trừ đúng số; mã dùng lại bị báo đã dùng | Có (22/12): mang đi 75.000 → 55.000; tại chỗ 10.000 → 0đ; mã sai, mã đã dùng bị từ chối |
| Đơn hàng (quản lý) | Quản lý → Đơn hàng → bấm một dòng | Tổng các dòng bằng Tổng thu ngày đó ở Doanh thu | Có (22/12): 2 đơn, 55.000đ khớp Doanh thu |
| Đối chiếu ca (quản lý) | Phân ca → bán tiền mặt → Đối chiếu ca → đầu ca 200.000, nhập số đếm → Chốt | Báo Thiếu / Thừa / Đủ đúng số | Có (22/12): đầu ca 200.000 + bán 55.000, đếm 250.000 → Thiếu 5.000đ |
| Giao diện UPD1.2 D | Mở từng trang ở cửa sổ 1280×800; bấm nút lưu; để trống danh sách | Không cuộn ngang, chip không bị cắt chữ; nút hiện "Đang lưu…"; thông báo ngắn tự tắt; danh sách trống có hướng dẫn | Một phần (18/12): Tổng quan, Đặt chỗ, Khách, Order, Thực đơn, Nhân viên, Gói & KM, Doanh thu, màn hình khóa, cả VI và EN. **Chưa**: hộp Check-in, Check-out, Bán gói, Thông tin của tôi |

## Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Đăng nhập báo lỗi cơ sở dữ liệu hoặc không kết nối được | Database nằm trong SQL Server của từng máy, không nằm trong folder dự án: máy mới phải cài SQL Server Express rồi bấm đúp `TaoDatabase.bat`. Nếu vẫn lỗi, đọc thông báo của `TaoDatabase.bat`: nó cho biết máy chưa cài SQL Server, dịch vụ chưa chạy, hay SQL Server có tên lạ (xem bước 3). |
| Báo sai tên đăng nhập hoặc mật khẩu dù nhập đúng | Kiểm tra đã chạy `seed.sql`; tài khoản có `TrangThai = 1` trong bảng `NhanVien`. |
| Build báo không chép được `StudyCafe_Ver1.exe` | Ứng dụng đang mở. Đóng hết cửa sổ Study Café rồi build lại. |
| Một chỗ hiện "Đang dùng" mãi | Khách chưa được check-out. Bấm vào chỗ đó trên sơ đồ hoặc nút "Check-out" ở bảng Phiên đang mở để thanh toán và trả chỗ. |
| Thanh toán báo "Số tiền đã thay đổi" | Vừa qua mốc 30 phút mới hoặc có người gọi thêm món, hoặc giá món vừa đổi. Xem lại hóa đơn rồi bấm thanh toán lần nữa. |
| Lỗi thiếu thủ tục `sp_xemhoadon` / `sp_chothoadon` | Database tạo từ trước bản UPD1.1. Bấm đúp lại `TaoDatabase.bat` hoặc chạy `lenhcosodulieu.sql` rồi `upd1_2.sql` (sqlcmd cần `-I`). |
| Trang Đặt chỗ báo hôm nay đã hết giờ nhận đặt | Sau 22:30 không còn mốc giờ nào trong ngày; chọn ngày khác. |
| Chạy script báo `Invalid column name 'ngayhethan'` (hoặc `tengoi`, `dongia`) | SQL Server cài collation tiếng Việt, coi "th", "ng" là một chữ cái nên tên cột phải viết đúng hoa thường. Đã sửa trong `lenhcosodulieu.sql`: lấy bản mới rồi bấm đúp lại `TaoDatabase.bat`. Script SQL mới phải viết tên bảng, cột đúng như `schema.sql`. |

## Hướng phát triển

Một số việc có đánh dấu `TODO [...]` trong code (điều hướng, chuông thông báo, ảnh đại diện, ca làm, ảnh phòng; tìm bằng Ctrl+F hoặc mở View, Task List trong Visual Studio). Các việc khác chưa đánh dấu.

1. **In hóa đơn** thẳng ra máy in (hiện lưu file `.txt` rồi in bằng Notepad).
2. Các trang Sơ đồ chỗ và Hóa đơn (đã ẩn khỏi menu ở UPD1.2 D); thêm / sửa loại gói thành viên.
3. Lấy ca làm thật từ bảng `PhanCa` cho dòng tên trên thanh trên (hiện đoán theo giờ máy), gom thông báo vào nút chuông.
4. Gõ PIN bằng bàn phím (hiện chỉ bấm trên bàn phím số của màn hình); đăng nhập bằng vân tay.
5. Ảnh riêng cho từng phòng, ảnh đại diện nhân viên.
6. Đưa chuỗi kết nối ra file cấu hình khi database nằm trên máy khác.
7. Đặt món trước khi khách đến.

`PROMPT_UPD1.2.md` là đề bài của bản UPD1.2 (đã làm), giữ lại để tham khảo.

## Lưu ý bảo mật

- Repo đang để công khai, nên tài khoản dùng thử trong `seed.sql` và PIN dùng thử trong `upd1_2.sql` ai cũng thấy. Trước khi dùng thật, đổi mật khẩu hoặc tạo tài khoản mới với mật khẩu băm khác, và không đưa mật khẩu thật lên repo.
- Chuỗi kết nối dùng Windows Authentication nên không chứa mật khẩu SQL Server. Nếu chuyển sang tài khoản SQL, đừng ghi mật khẩu vào code.
- Mọi truy vấn đều dùng tham số, không ghép chuỗi, để tránh SQL injection.
