# Ghost Bubble Adventure · Đối soát, UMP và RAM quảng cáo

24/12/2026 · Sau Internal 14 · **BLOCKED đối với RC**

Không đổi Production 11, bản 14 trên Play, package phát hành, signing, giá, lựa chọn riêng tư hay dữ liệu thanh toán. Không mua thêm, không chạy quảng cáo thật, không khởi tạo dịch vụ trả phí. Thay đổi dưới đây ở nhánh phát triển. Không tạo phiên bản Play 15.

> Cập nhật sau báo cáo. Theo quyết định của Owner, dừng đối soát hồi tố đơn thử và bỏ việc này khỏi điều kiện RC. Nội dung bên dưới là kết quả lịch sử. Xem [trạng thái mới](GBA08_AD_CONTROL.md).

## 1. Đối soát IAP

**Đã khắc phục trên nhánh**. Khi tiền kiếm được không đủ, Continue có thể hỏi ví mua qua Progress.StoreBalance. Trước đây đường này trả về cả ví đang chờ Play xác nhận, dù nút đổi vé đã khóa. PlayWallet.Spendable chỉ cho dùng ví đang hoạt động, đã xác nhận, không có khoản đang dành cho Continue và không chờ kiểm tra hoàn tiền. Shop giải thích khi ví bị khóa để kiểm tra hoàn tiền. Không gộp tiền kiếm được với tiền mua.

**Samsung SM-G998B, chỉ đọc**. Internal 14 do Play cài vẫn có đúng một khoản thử 100 xu, 0 vé ở trạng thái Granted chưa xác nhận. Đơn thử đã hiển thị hoàn tiền trên Play trước khi bản 13 ghi ví. Xem [diễn biến Internal 14](GBA08_INTERNAL_14.md). Không dùng số tiền, thời gian, email hoặc danh sách trống để suy ra đúng giao dịch. Không ghi ví, cấp lại, xác nhận hoặc tự trừ xu.

**BLOCKED với đơn cũ**. Owner xác nhận chưa có nguồn xác thực Publisher. ReviewHeldTest.py kiểm tra bản cài, checksum, phiên bản và xung đột bản lưu. Tùy chọn --publisher dùng quyền đọc trong terminal riêng, duyệt phân trang, so dấu vân tay token rồi kiểm tra đơn thử, tài khoản, SKU, lựa chọn mua, số lượng và trạng thái hủy. Không lưu mã truy cập. Chưa chạy nhánh API thật. Không thấy đơn trong cửa sổ tra cứu không đủ để kết luận. API giới hạn khoảng tra cứu về trước 30 ngày. [Voided Purchases](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.voidedpurchases/list)

**Điều kiện đóng**. Cần quyền đọc giới hạn cho ứng dụng trong môi trường tin cậy. Đối chiếu đúng token sớm, lưu kết luận có thể kiểm toán và dùng luồng xử lý quyền lợi đã xác thực. Công cụ đối chiếu không tự điều chỉnh số dư. Chưa có dịch vụ xác minh giao dịch thật và đồng bộ thu hồi giữa thiết bị. [Google Play Billing security](https://developer.android.com/google/play/billing/security)

## 2. UMP và quảng cáo

- GuestAds không cho yêu cầu quảng cáo sau lỗi hoặc trạng thái chưa xác định, kể cả khi biểu mẫu đóng. Trạng thái trước bị xóa khi gặp lỗi. Vẫn cần canRequestAds. Không ép lựa chọn của người dùng.
- Đã xem trực tiếp AdMob cho Ghost Bubble Adventure. European regulations và US states đều ở trạng thái bản nháp. Không bật công tắc xuất bản vì có thể ảnh hưởng Production 11.
- Hai máy ảo Android 35 riêng, dữ liệu mới, UMP 4.0.0 với App ID đã cấu hình và chỉ đơn vị quảng cáo mẫu. Đã mở Settings → Privacy → Ad privacy choices ở EEA và REGULATED_US_STATE. Cả hai đều hiện “No privacy form required now”. Có log privacy refreshed và cảnh báo Metrics reporting URL is not set yet. Lần dò EEA ban đầu dừng vì pm path trả mã 1 khi chưa cài. Đã đổi sang pm list packages và chạy lại thành công. Địa lý giả lập chỉ dùng cho hai APK tạm. [Hướng dẫn UMP](https://developers.google.com/admob/android/privacy)
- **NOT_RUN** với biểu mẫu bắt buộc, chấp thuận, từ chối, thay đổi lựa chọn và xác minh lưu lại sau khởi động. Cần môi trường AdMob có thông báo được phân phối. Ưu tiên App ID thử riêng nếu có, không bật bản nháp trên app đang phát hành khi chưa có quyết định của Owner.

## 3. RAM trên Samsung

**FAILED**. Mục tiêu khi xem quảng cáo dưới 350 MiB. Bản QA riêng 12, Original, GLES3, ARM64, Google Mobile Ads 25.6.0. Không giảm độ phân giải hay chất lượng. Dọn cache ảnh của cảnh trước UnloadUnusedAssets, kiểm tra lại mã yêu cầu để bỏ tác vụ lỗi thời. Hai lượt video mẫu trong cùng tiến trình, không bật banner hay interstitial. Mỗi lần có một callback earned, đóng và báo một vé thử. Ví chơi QA sau thử vẫn 50 xu và 0 vé. Đã tắt mẫu và trả QA về Christmas, màn hình chính có Resume.

Số đo của tiến trình game từ dumpsys meminfo, KiB chia 1024. GL là một phần của Graphics. Mốc thời gian dựa trên đồng hồ thiết bị đến giây.

| Mốc | PSS MiB | Graphics | GL | Private Other | Java | Native | RSS |
|---|---:|---:|---:|---:|---:|---:|---:|
| Trước khởi tạo SDK | 208,00 | 53,46 | 30,00 | 70,84 | 3,48 | 29,22 | 390,81 |
| Cuối quảng cáo 1, quan sát được | 456,79 | 194,14 | 152,67 | 96,45 | 41,75 | 59,87 | 682,29 |
| Trước quảng cáo 2 | 299,90 | 58,40 | 34,95 | 81,98 | 34,70 | 58,09 | 527,76 |
| Đỉnh quảng cáo 2 | 590,11 | 321,37 | 279,90 | 104,54 | 36,36 | 60,43 | 818,50 |
| Khoảng 42 giây sau khi đóng | 309,70 | 67,64 | 44,18 | 82,80 | 35,62 | 57,21 | 538,19 |

Lượt 1 thiếu đoạn chuyển sang AdActivity. Bộ đo dừng vì mất focus (cold, 7 mẫu, mã 42), thu tiếp cuối video (end, 28 mẫu). Chuỗi end chồng thời gian với warm. Không cộng hai chuỗi như hai lượt độc lập. Lượt 2 có 50 mẫu warm, 14 mẫu vượt ngưỡng. Khi video đang phát đã có mẫu 408,30 MiB. Đỉnh rơi gần sự kiện earned, trước khi đóng. Sau khi đóng, mức 309,70 MiB vẫn cao hơn mốc 300 MiB thông thường. Chưa đo lại gameplay dài hạn.

Graphics tăng khoảng 263 MiB trên tổng mức tăng 290 MiB ở lượt 2. Riêng Graphics và Private Other tại đỉnh đã hơn 425 MiB. Chỉ giảm Java và Native không đủ ở mốc đó. Chưa phân tách bộ đệm trình phát, WebView và bề mặt game. Hai lượt chưa đủ kết luận rò rỉ. Không coi chênh lệch với Internal 14 (444,87 MiB trên nội dung khác) là thay đổi hiệu năng đã được chứng minh.

**Bước tiếp theo**. Dùng cùng thiết bị và nội dung để đối chiếu bề mặt Unity, AdActivity và bộ giải mã ở lúc phát, chuyển sang màn cuối và sau khi đóng. Cần so sánh với host Android chỉ tải quảng cáo mẫu để xác định phần bộ nhớ có thể thu hồi. Không bỏ mẫu đỉnh, chuyển tiến trình để né phép đo hay tự nâng ngưỡng.

## 4. Kiểm tra và bàn giao

- 60/60 PlayIntegration, 11/11 GBA08. Các kiểm tra Publisher dùng dữ liệu giả lập.
- Unity 6000.3.28f1, Android. IntegrationChecks.Run hoàn tất nhưng lần đầu thoát mã 132, chẩn đoán liên quan Analytics khi đóng Editor. Tắt tự khởi tạo Analytics riêng trong host tạm rồi chạy lại mã 0. Không đổi ProjectSettings của game.
- Biên dịch thêm GB_PRODUCTION_COMMERCE trong Editor ngoại tuyến với trường khóa rỗng. Phát hiện và sửa khai báo trùng player/Busy giữa ví thử và ví mua, sau đó sửa thiếu MemoryPlatform cho kiểm tra Editor. Không đưa lớp mô phỏng vào player thương mại. Đã chạy lại mã 0, kiểm tra thực tế đường Progress.AidWallet trên hồ sơ bộ nhớ với vé kiếm được, khoản giữ, khoản đã xác nhận và hoàn tiền. Không kiểm thử thanh toán thật.
- APK Guest QA 2.0.0 (12) 52.420.903 byte, SHA-256 `2fd589a96816eae0533965cad44e6f03e865fb13dbf5a388ebda3231a942b3eb`. Đã kiểm tra chữ ký, căn chỉnh 16 KiB, gói, kiến trúc và cài đè QA riêng. APK được tạo trước chỉnh sửa điều kiện biên dịch Editor và bộ kiểm tra thương mại, không chứa các nhánh đó. Không dùng APK này để thử mua qua Play. Không build AAB hoặc đẩy kênh mới.
- ZIP cung cấp REPORT.md, OWNER_REVIEW.html, ARTIFACTS.json, SHA256SUMS, APK QA, ảnh, số đo và log đã lọc. Không chứa nội dung ví, khóa, danh tính tài khoản, APK ép vùng hay bộ nhớ đệm.
