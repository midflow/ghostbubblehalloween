# Ghost Bubble Adventure · Internal Testing 13

**AAB đã ký tại máy build. Nghiệm thu qua Play trên Samsung còn bị chặn.** Không có thay đổi trên Play Console. Không dùng bản này cho Production.

## Bản dựng

- Từ 5bcbaa6, package com.midflow.ghostbubble, 2.0.0 (13), target 36, ARM64 IL2CPP, OpenGL ES 3. Mã 13 cao hơn bản 11 và ứng viên 12 cục bộ. Cần kiểm tra lại mã còn trống ngay trước khi tải lên.
- 54.998.950 byte. SHA-256 `6c9e3913b446f3802c1a13f3f2082fb948b8ab623254521940826d692967a147`. Chữ ký JAR hợp lệ và chứng thư upload trùng AAB 11 lưu trên máy. Chữ ký ứng dụng do Play phân phối cần so riêng trên thiết bị.
- Games v2 22.1.0, Unity IAP 5.6.2, Billing 9.0.0, Mobile Ads 25.6.0, UMP 4.0.0. Giữ nguyên cấu hình ứng dụng cho UMP. Quảng cáo mẫu dùng ba đơn vị của Google. Bản Internal loại quyền AD_ID và AdServices, không thay khai báo Production. Nếu Play báo xung đột quyền, dừng ở bản nháp và lưu cảnh báo.
- Dùng ví thử riêng cho từng tài khoản PGS. Đối chiếu mã tài khoản trong đơn chỉ giúp nhận diện ví. Kiểm tra phía client không bảo đảm phương thức thanh toán là thẻ thử. Không có xác minh máy chủ mới hay đồng bộ cloud trong phạm vi này.

## Bằng chứng

| Hạng mục | Kết quả |
|---|---|
| Xuất Unity và Gradle offline | PASS. 45 sprite, 150 màn, có cảnh báo API cũ CS0618 |
| Kiểm tra gói | PASS. Manifest và mã Games đã biên dịch, Billing, bốn SKU, ba mã mẫu trong DEX, trì hoãn đo lường, không có shop Production hay công cụ tạo kết quả QA |
| Ký và giải mã lỗi | PASS. bundletool, kiểm tra căn chỉnh ELF 16 KB, 3/3 Build ID trùng symbol, mapping R8 cùng lần build. llvm-readelf cảnh báo thiếu dynamic table trên tệp symbol tách rời |
| Kiểm thử cục bộ | PASS. 53 bài PlayIntegration và 9 bài GBA08. Unity IntegrationChecks kiểm tra giá, ví, cấp trùng, đơn chờ, hoàn tiền, đổi tài khoản và chính sách quảng cáo bằng dữ liệu mô phỏng |
| Tương thích | Profile và ProfileStore trùng mã nguồn 813f8cd. Chưa kiểm chứng dữ liệu thật sau cập nhật |
| Samsung SM-G998B | BLOCKED. Chỉ có com.midflow.ghostbubble.qa (12). Đọc được chữ ký và lịch sử cài của gói QA. Không thể dùng làm mốc 11 |
| Cập nhật Play 11 → 13, đăng nhập PGS, giá và giao dịch thử, hiển thị QC, UMP | NOT_RUN. Không có bản 11 trên máy và chưa phân phối bản 13 |
| Chạy dài và Restart | Không chạy lại. Kết quả 50 vòng trong hồ sơ GBA-08 thuộc QA 12, không đại diện bộ nhớ khi tải quảng cáo trên 13 |

Bản xuất đầu bị chặn vì còn lớp MemoryPlatform. Đã loại lớp này khỏi Internal và kiểm tra lại gói xuất mới trước và sau khi ký. Đã bổ sung ca hồi quy cho Samsung có nhiều hồ sơ và các khối User lặp lại. Không sửa gameplay, giao diện, tài nguyên hay logic lưu dữ liệu.

## Trình tự nghiệm thu

1. Giữ nguyên hồ sơ Android và thiết bị. Cài từ Google Play khi Play còn cung cấp bản 11. Ghi lại màn mở cao nhất, sao, xu, vé, mạng và mốc hồi, ngôn ngữ, tùy chọn âm thanh. Chạy samsung_upgrade.py ở bước before trước khi đưa 13 đến nhóm thử. Nếu chưa cài được 11, ghi BLOCKED và không dùng cài mới để kết luận.
2. Chỉ khi được phép, phân phối riêng Internal cho nhóm thử hiện có, rồi dùng nút Cập nhật trên Play. Chạy after. So lại dữ liệu sau lần mở đầu và sau mở lại. Tính cả hồi mạng tự nhiên. Không gỡ ứng dụng hay xóa dữ liệu. Khi đã cập nhật, không thể kiểm tra quay lại bản thấp hơn theo cùng quy trình.
3. Bộ sưu tập ma → Hồ sơ → Google Play Games. Đối chiếu hồ sơ của riêng trò chơi. Thử vào lại khi mất mạng và đăng nhập lại khi có mạng. Không lưu tên tài khoản hoặc token vào bằng chứng.
4. Shop → Giá Play → đăng nhập → Mở ví thử → Tra giá Google Play. Xác nhận đủ 100 xu, 500 xu, 1 vé và 5 vé. Kiểm tra tài khoản mua trên Google Play thuộc License testers. Hủy ngay nếu không có thẻ thử hoặc thấy phương thức thật. Kiểm tra hủy giữ nguyên số dư. Chỉ thử một giao dịch bằng thẻ thử được xác nhận, kiểm tra cấp đúng một lần sau mở lại và ví kia không thay đổi. [Hướng dẫn thử Billing của Google](https://developer.android.com/google/play/billing/test).
5. Shop → QC thử → Bật QC thử. Kiểm tra banner và đóng, toàn màn, video xem trước không cộng thưởng. Không nhấn nội dung quảng cáo. Kiểm tra nhận thưởng tự nguyện riêng tại vị trí có đề nghị hợp lệ. Dừng nếu không thấy chỉ báo thử. [Đơn vị quảng cáo mẫu](https://developers.google.com/admob/android/test-ads).
6. Cài đặt → Riêng tư → Tùy chọn quảng cáo. UMP cập nhật thông tin khi mở ứng dụng và xử lý biểu mẫu cần thiết khi bật mẫu. Ghi riêng trường hợp không cần biểu mẫu, lỗi mạng và biểu mẫu thực sự hiện. Không ép vùng, đặt lại hay tự chọn thay người dùng. [Tài liệu UMP](https://developers.google.com/admob/android/privacy).

Nếu mã 13 đã được dùng trên Play, ứng viên thương mại sau đó cần mã cao hơn để cập nhật thiết bị thử. Không đưa ví thử và quảng cáo mẫu sang Production.
