# Ghost Bubble Adventure · Samsung SM-G998B · Internal 11 → 13

## Phân phối qua Google Play

- Chỉ nhóm License testers hiện có (6 thành viên). Không sửa danh sách. Play Console xác nhận đã phát hành nội bộ lần lượt 11 và 13 (2.0.0). Bản 13 nhận ReTrace và native symbols. Ghi chú EN/VI yêu cầu dùng thẻ thử.
- Bản 11 dùng lại App Bundle trên Play. Đã đối chiếu chứng thư APK chung, không cài qua ADB. Samsung nhận 8 → 11 → 13 từ com.android.vending. Gói QA 12 tách biệt. Không thay đổi Production, signing hoặc khai báo chung. Play cảnh báo AD_ID do bản 13 dùng mẫu và không có quyền này. Không chuyển bản thử lên Production.
- AAB 13 từ bc0a072e, SHA-256 `6c9e3913b446f3802c1a13f3f2082fb948b8ab623254521940826d692967a147`. Phiên bản thương mại sau phải cao hơn 13 để cập nhật nhóm thử.

## Mốc thực tế

- PASS nâng cấp tại chỗ. samsung_upgrade.py xác nhận package, nguồn Play, chứng thư, ngày cài đầu tiên không đổi và thời điểm cập nhật tăng.
- PASS dữ liệu quan sát được. Chơi màn 1 đạt 14.550 điểm và 2 sao trên 11. Sau cập nhật vẫn có 2 sao, màn 2 mở, 60 xu, 5 ngọc và 5/5 mạng. Tiếng Việt và giảm chuyển động được giữ, sau đó đã trả về tiếng Anh và tắt giảm chuyển động như ban đầu.
- PASS đăng nhập PGS trên một hồ sơ. Không suy rộng sang đồng bộ cloud, thành tích hoặc bảng xếp hạng.
- PASS lấy giá Google Play. 100 xu 52.000 đ, 500 xu 208.000 đ, 1 vé 13.000 đ và 5 vé 52.000 đ. Hủy lần đầu hiển thị Cancelled • No grant, ví thử vẫn 0 xu và 0 vé. Lần hai Google Play xác nhận thẻ thử luôn phê duyệt và không tính phí, sau đó hiển thị Thanh toán thành công cho 100 xu. Không giao dịch thật.
- UMP trả về No form available for this device khi mở Ad privacy choices. Không ép vùng hay reset. Chưa kiểm chứng luồng biểu mẫu bắt buộc.

## Trạng thái còn mở

- BLOCKED sau đơn thử. Play đang chờ chủ tài khoản chọn chế độ xác minh giao dịch mua. Không thay cài đặt bảo mật. Sau khi chủ tài khoản hoàn tất, chỉ kiểm tra ví thử và mở lại game để kiểm tra 100 xu, 0 vé, không cấp trùng và ví thường vẫn 60 xu. Không mua lại.
- NOT_RUN hiển thị banner, toàn màn hình và rewarded trên Samsung 13. Chỉ dùng Shop → Test ads và xác nhận nhãn thử.
- Chưa nghiệm thu RC. Không phát hành Production.

## Bằng chứng build trước khi phân phối

## Bản dựng

- Từ 5bcbaa6, package com.midflow.ghostbubble, 2.0.0 (13), target 36, ARM64 IL2CPP, OpenGL ES 3. Mã 13 cao hơn bản 11 và ứng viên 12 cục bộ.
- 54.998.950 byte. SHA-256 `6c9e3913b446f3802c1a13f3f2082fb948b8ab623254521940826d692967a147`. Chữ ký JAR hợp lệ và chứng thư upload trùng AAB 11 lưu trên máy. Chữ ký ứng dụng do Play phân phối cần so riêng trên thiết bị.
- Games v2 22.1.0, Unity IAP 5.6.2, Billing 9.0.0, Mobile Ads 25.6.0, UMP 4.0.0. Giữ nguyên cấu hình ứng dụng cho UMP. Quảng cáo mẫu dùng ba đơn vị của Google. Bản Internal loại quyền AD_ID và AdServices, không thay khai báo Production.
- Dùng ví thử riêng cho từng tài khoản PGS. Đối chiếu mã tài khoản trong đơn chỉ giúp nhận diện ví. Kiểm tra phía client không bảo đảm phương thức thanh toán là thẻ thử. Không có xác minh máy chủ mới hay đồng bộ cloud trong phạm vi này.

## Bằng chứng

| Hạng mục | Kết quả |
|---|---|
| Xuất Unity và Gradle offline | PASS. 45 sprite, 150 màn, có cảnh báo API cũ CS0618 |
| Kiểm tra gói | PASS. Manifest và mã Games đã biên dịch, Billing, bốn SKU, ba mã mẫu trong DEX, trì hoãn đo lường, không có shop Production hay công cụ tạo kết quả QA |
| Ký và giải mã lỗi | PASS. bundletool, kiểm tra căn chỉnh ELF 16 KB, 3/3 Build ID trùng symbol, mapping R8 cùng lần build. llvm-readelf cảnh báo thiếu dynamic table trên tệp symbol tách rời |
| Kiểm thử cục bộ | PASS. 53 bài PlayIntegration và 9 bài GBA08. Unity IntegrationChecks kiểm tra giá, ví, cấp trùng, đơn chờ, hoàn tiền, đổi tài khoản và chính sách quảng cáo bằng dữ liệu mô phỏng |
| Tương thích | Profile và ProfileStore trùng mã nguồn 813f8cd. Xem đối chiếu thực tế ở trên |
