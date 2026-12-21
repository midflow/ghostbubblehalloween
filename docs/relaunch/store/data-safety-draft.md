# Dự thảo khai báo cho com.midflow.ghostbubble

**Production 10 · chưa gửi**. AdMob, đăng nhập Play Games và bốn gói tiêu hao qua Google Play. Bản 8 dùng quảng cáo mẫu và ví thử. Đây là phân tích source, chưa có bản ghi lưu lượng trên bản phân phối. Tại [Play Console](https://play.google.com/console/) → **Policy and programs → App content → Data safety → Start**, đánh giá tất cả biến thể có thể phân phối, bao gồm SDK bên thứ ba. Không chọn “No data collected” chỉ vì chơi ngoại tuyến được. Đối chiếu [hướng dẫn Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en).

| Nguồn | Dữ liệu, mục đích và cách đánh dấu dự kiến | Điều cần xác minh trước khi gửi |
|---|---|---|
| Lưu game và PlayerPrefs | Tiến trình, vật phẩm, điểm, lựa chọn cục bộ để chơi tiếp. Không đánh dấu truyền chỉ vì có lưu tại máy | Kiểm tra backup Android, đồng bộ, log hỗ trợ và bản cấu hình phát hành |
| Google Mobile Ads 25.6.0 | [Google công bố](https://developers.google.com/admob/android/privacy/play-data-disclosure) thu thập và chia sẻ IP có thể suy ra vị trí gần đúng, tương tác ứng dụng/quảng cáo, chẩn đoán, thông tin lỗi và định danh thiết bị/tài khoản. Rà các nhóm Approximate location, App interactions, Crash logs, Diagnostics, Device or other IDs, User IDs. Mục đích quảng cáo, phân tích và chống gian lận | Kiểm tra client khởi tạo lúc nào, cấu hình vùng, SDK trung gian, định danh thực gửi, ngoại lệ chia sẻ và lựa chọn trước/sau từ chối. Không có quyền AD_ID không loại trừ các ID khác |
| UMP 4.0.0 | GuestAds.java cập nhật consent khi mở game, hiển thị biểu mẫu khi cần, có Privacy options. Rà trạng thái lựa chọn, IP, thiết bị khi lấy cấu hình | Thử cold start, mất mạng, từ chối và rút lại. Không khẳng định mọi truyền dữ liệu đều tùy chọn nếu SDK gọi trước thao tác |
| Unity IAP 5.6.2, Play Billing 9.0.0 | PlayCatalog truy vấn giá. Ví trên thiết bị nhận callback và kiểm tra chữ ký đơn bằng khóa công khai. Rà mã liên kết tài khoản, Purchase history, User IDs, mã sản phẩm, token và trạng thái cấp quyền để cung cấp dịch vụ và chống trùng | Xác định endpoint Unity/Google, dữ liệu nhận bởi nhà phát triển, thời gian lưu giao dịch và xử lý hoàn tiền. Không xem tra cứu giá là thu thập số thẻ |
| Play Games Unity 2.3.0, Games v2 22.1.0, Nearby 18.5.0 | PGS có thể tự đăng nhập và phân tách ví. Chưa có cloud. Rà ID người chơi, hồ sơ, điểm, thành tích, nội dung save cho quản lý tài khoản và chức năng game | Kiểm tra đăng nhập tự động, quyền hiển thị công khai, đổi tài khoản, xóa và giới hạn đồng bộ. Chỉ có dependency Nearby chưa chứng minh có truy cập vị trí |
| Unity 6000.3.28f1 | UnityConnectSettings tắt Unity Analytics, Cloud Diagnostics và Unity Ads trong source. Không suy từ đó rằng toàn bộ SDK ngừng truyền | So cấu hình host cuối và graph Gradle, kiểm tra dịch vụ Unity do IAP khởi tạo, chẩn đoán, mã hóa khi truyền và lưu giữ |
| Hỗ trợ | Nếu chỉ liên hệ qua email ngoài app, mô tả email và nội dung trong chính sách. Đánh giá lại nếu có biểu mẫu trong app | Xác nhận kênh nhận, thời hạn lưu và xử lý yêu cầu xóa |

Với từng nhóm xác minh Collected, Shared, xử lý tạm thời, bắt buộc hoặc tùy chọn, mục đích và mã hóa. Không cam kết xóa dữ liệu do Google lưu độc lập. Nếu cho tạo tài khoản trong app, chuẩn bị quy trình xóa trong và ngoài app theo [User Data](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en). Lưu bản đối chiếu không chứa ID cá nhân, token hay hóa đơn.

## Quyền dự kiến từ AuditGuest.py

- INTERNET và ACCESS_NETWORK_STATE phục vụ dịch vụ mạng, báo giá, UMP và quảng cáo. VIBRATE phục vụ phản hồi rung. BILLING phục vụ truy vấn giá và thanh toán thử.
- WAKE_LOCK và FOREGROUND_SERVICE cần truy nguồn trong manifest merger report, xác định dịch vụ thực dùng và gỡ nếu vô dụng sau kiểm thử. Nếu có hoạt động foreground, kiểm tra loại, quyền tương ứng và [khai báo trên Play](https://support.google.com/googleplay/android-developer/answer/13392821?hl=en). Không điền lý do giả cho SDK.
- Quyền riêng com.midflow.ghostbubble.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION bảo vệ receiver nội bộ. Kiểm tra protectionLevel và thành phần exported trên split cài thực.
- Không dự kiến CAMERA, READ_CONTACTS, vị trí chính xác hoặc đọc tệp app cũ. Chạy lại AuditGuest và kiểm tra split trước khi xác nhận. APK QA không thay thế manifest Play.
