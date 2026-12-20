# GB-RELAUNCH-01

Dùng [checklist năm giai đoạn](relaunch/OWNER_SETUP_GUIDE_VI.md) và [một biểu mẫu riêng](relaunch/OWNER_CONFIG_INPUT_TEMPLATE.json). Không gửi mật khẩu hoặc khóa bí mật.

## GBA-R06 • Ghost Bubble Adventure

1. Trong [Play Console](https://play.google.com/console), chọn Ghost Bubble Adventure, kiểm tra `com.midflow.ghostbubble`. Mở Test and release → Latest releases and bundles. Dùng bộ chọn phiên bản trên cùng bên phải, chọn **5 (2.0.0)** → Downloads → Assets. Nếu chưa có native debug symbols, bấm mũi tên tải lên cạnh **Native debug symbols** và chọn `symbols/5/native-debug-symbols.zip` trong gói QA đã giải nén. Kiểm tra tệp đã xuất hiện đúng phiên bản. Nếu đã có tệp, không thay thế tự động. Giữ nguyên ReTrace mapping. Xem [hướng dẫn của Google](https://support.google.com/googleplay/android-developer/answer/9848633?hl=en).
2. Bản 6 mới ký nội bộ trên host. Chỉ sau khi AAB 6 được đưa lên đúng kênh Internal Testing, lặp lại bước trên với **6** và `symbols/6/native-debug-symbols.zip`. Không tráo hai tệp. APK thử trên GBQA có chữ ký debug, không cài đè bản Play trên Xiaomi.
3. Khi cho phép đo riêng trên Xiaomi, giữ nguyên độ phân giải, GLES3, chất lượng, mạng và màn hình Shop. Đo hai tiến trình khởi động mới cùng bản, cùng thời lượng, một bên chỉ bật mẫu, một bên hiển thị và tắt banner mẫu. Ghi mốc 0/30/60/120 giây và 10 chu kỳ, Graphics, WebView, renderer, mức nền không quảng cáo và thử lại trên thiết bị ít RAM. Chưa phê duyệt ngoại lệ 250 MiB.
4. Trước khi mở thương mại cần môi trường xác minh tin cậy, quyền Publisher giới hạn và kho giao dịch bền vững. Không đưa thông tin xác thực vào game. Chỉ kiểm tra đơn thử đã có khi có quyền. Kiểm tra cấu hình thông báo quyền riêng tư UMP theo khu vực, từ chối, đổi lựa chọn, mất mạng và mở lại. Không bật quảng cáo thật hoặc giao dịch thật.
