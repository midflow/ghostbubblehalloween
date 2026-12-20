# GB-RELAUNCH-01

Dùng [checklist năm giai đoạn](relaunch/OWNER_SETUP_GUIDE_VI.md) và [một biểu mẫu riêng](relaunch/OWNER_CONFIG_INPUT_TEMPLATE.json). Không gửi mật khẩu hoặc khóa bí mật.

## GBA-R07 • Ghost Bubble Adventure

1. Trong [Play Console](https://play.google.com/console), chọn Ghost Bubble Adventure, kiểm tra `com.midflow.ghostbubble`. Mở Test and release → Latest releases and bundles. Dùng bộ chọn phiên bản trên cùng bên phải, chọn **5 (2.0.0)** → Downloads → Assets. Nếu chưa có native debug symbols, bấm mũi tên tải lên cạnh **Native debug symbols** và chọn `symbols/5/native-debug-symbols.zip` trong gói QA đã giải nén. Kiểm tra tệp đã xuất hiện đúng phiên bản. Nếu đã có tệp, không thay thế tự động. Giữ nguyên ReTrace mapping. Xem [hướng dẫn của Google](https://support.google.com/googleplay/android-developer/answer/9848633?hl=en).
2. Bản 6 mới ký nội bộ trên host. Chỉ sau khi AAB 6 được đưa lên đúng kênh Internal Testing, lặp lại bước trên với **6** và `symbols/6/native-debug-symbols.zip`. Không tráo hai tệp. APK thử trên GBQA có chữ ký debug, không cài đè bản Play trên Xiaomi.
3. Bản 7 thay thế bản 6 cho lần thử tiếp theo. Khi đưa bản 7 lên Internal Testing, chọn symbols đúng phiên bản từ `symbols/7/native-debug-symbols.zip`. Không cần tải bản 6 lên để làm bước này.
4. Khi cho phép dùng Xiaomi, xác nhận ngưỡng PSS ứng dụng ≤300 MiB khi chơi thông thường, ≤350 MiB trong và sau quảng cáo. Giữ nguyên độ phân giải và GLES3. Đánh giá trong QA trên thiết bị thật cùng FPS, phục hồi sau khi chạy nền, crash/ANR và áp lực bộ nhớ trên máy cấu hình thấp. Đã tạm dừng tối ưu chuyên sâu. Không cần xin ngoại lệ 250 MiB.
5. Trước khi mở thương mại cần môi trường xác minh tin cậy, quyền Publisher giới hạn và kho giao dịch bền vững. Không đưa thông tin xác thực vào game. Chỉ kiểm tra đơn thử đã có khi có quyền. Kiểm tra cấu hình thông báo quyền riêng tư UMP theo khu vực, từ chối, đổi lựa chọn, mất mạng và mở lại. Không bật quảng cáo thật hoặc giao dịch thật.
